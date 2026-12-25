using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Domain;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;

namespace FitBite_DesktopApp.Application.Services
{
    // Logica del bot de Telegram: valida la lista blanca y responde consultas
    // usando los mismos servicios del negocio (productos, ventas, inventario,
    // finanzas y encargos). Cada comando lee la base en vivo, sin cache.
    public class TelegramBotService
    {
        private readonly ITelegramBotApi _api;
        private readonly ProductoService _productos;
        private readonly VentaService _ventas;
        private readonly InventarioService _inventario;
        private readonly MetodoPagoService _metodosPago;
        private readonly FinanzaService _finanzas;
        private readonly EncargoService _encargos;
        private readonly ConfiguracionNegocioService _configuracionNegocio;
        private readonly ILogger<TelegramBotService> _logger;

        public TelegramBotService(
            ITelegramBotApi api,
            ProductoService productos,
            VentaService ventas,
            InventarioService inventario,
            MetodoPagoService metodosPago,
            FinanzaService finanzas,
            EncargoService encargos,
            ConfiguracionNegocioService configuracionNegocio,
            ILogger<TelegramBotService> logger)
        {
            _api = api;
            _productos = productos;
            _ventas = ventas;
            _inventario = inventario;
            _metodosPago = metodosPago;
            _finanzas = finanzas;
            _encargos = encargos;
            _configuracionNegocio = configuracionNegocio;
            _logger = logger;
        }

        public async Task ProcesarActualizacionAsync(
            ConfiguracionTelegram configuracion,
            ActualizacionTelegram actualizacion,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(configuracion);
            ArgumentNullException.ThrowIfNull(actualizacion);

            if (!configuracion.Activo)
                return;

            // Lista blanca: cualquier chat que no este autorizado se ignora sin responder.
            if (configuracion.ChatsPermitidos == null || !configuracion.ChatsPermitidos.Contains(actualizacion.ChatId))
            {
                _logger.LogWarning("Mensaje de Telegram ignorado: el chat {ChatId} no esta autorizado.", actualizacion.ChatId);
                return;
            }

            string texto = actualizacion.Texto?.Trim() ?? string.Empty;
            if (texto.Length == 0)
                return;

            _logger.LogInformation("Comando de Telegram recibido de {Usuario}: {Texto}",
                actualizacion.NombreUsuario ?? actualizacion.ChatId.ToString(), texto);

            string respuesta = await ConstruirRespuestaAsync(texto, ct);
            await _api.EnviarMensajeAsync(configuracion.Token, actualizacion.ChatId, respuesta, ct);
        }

        public async Task<string> ConstruirRespuestaAsync(string texto, CancellationToken ct = default)
        {
            texto = (texto ?? string.Empty).Trim();
            if (!texto.StartsWith('/'))
            {
                return "No entendi. Los comandos empiezan con /. Escribe /ayuda para ver la lista. " +
                       "Ejemplos: /sell muffin 2, /stock muffin, /entrada muffin 20";
            }

            string[] partes = texto.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            string comando = partes[0].ToLowerInvariant();

            // Permite "/resumen@MiBot" cuando el bot esta en grupos.
            int arroba = comando.IndexOf('@');
            if (arroba >= 0)
                comando = comando[..arroba];

            string argumento = partes.Length > 1 ? partes[1].Trim() : string.Empty;

            try
            {
                return comando switch
                {
                    "/start" or "/ayuda" => Ayuda(),
                    "/productos" => await ListarProductosAsync(ct),
                    "/buscar" => await BuscarProductosAsync(argumento, ct),
                    "/stock" => await ConsultarStockAsync(argumento, ct),
                    "/sell" or "/vender" => await VenderAsync(argumento, ct),
                    "/entrada" or "/agregar" or "/reponer" => await AgregarStockAsync(argumento, ct),
                    "/stockbajo" => await ListarStockBajoAsync(ct),
                    "/resumen" => await ResumenAsync(argumento, ct),
                    "/encargos" => await ListarEncargosPendientesAsync(ct),
                    _ => "No conozco ese comando. Escribe /ayuda para ver las opciones."
                };
            }
            catch (ReglaNegocioException ex)
            {
                // Reglas de negocio, stock insuficiente y "no encontrado": se responde el mensaje tal cual.
                return ex.Message;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando el comando de Telegram: {Texto}", texto);
                return "Ocurrio un error al procesar el comando. Intenta de nuevo.";
            }
        }

        private static string Ayuda() =>
            "Hola, soy el bot de FitBite.\n" +
            "Comandos disponibles:\n" +
            "/sell <producto> <cantidad> - Registra una venta (ej. /sell muffin 2)\n" +
            "/stock <producto> - Muestra cuanto stock hay (ej. /stock muffin)\n" +
            "/entrada <producto> <cantidad> - Agrega stock (ej. /entrada muffin 20)\n" +
            "/productos - Productos activos con precio y stock\n" +
            "/buscar <texto> - Busca productos por nombre\n" +
            "/stockbajo - Productos con stock bajo\n" +
            "/resumen [dia|semana|mes|anio] - Resumen de finanzas (por defecto dia)\n" +
            "/encargos - Encargos pendientes\n" +
            "/ayuda - Ver esta ayuda";

        private async Task<string> ListarProductosAsync(CancellationToken ct)
        {
            // Se consulta la base en vivo en cada comando: los productos nuevos
            // o con stock recien cambiado aparecen sin reiniciar el bot.
            var productos = (await _productos.ObtenerActivosAsync(ct))
                .Where(SeVendeEnBase)
                .ToList();
            if (productos.Count == 0)
                return "No hay productos activos.";

            string moneda = await ObtenerMonedaAsync(ct);
            var sb = new StringBuilder("Productos activos:\n");
            foreach (var producto in productos)
            {
                decimal precio = PrecioBase(producto);
                string disponibilidad = producto.StockActual <= 0
                    ? "AGOTADO - no hay stock"
                    : $"stock {Cantidad(producto.StockActual)}";
                sb.AppendLine($"- {producto.Nombre}: {Dinero(precio, moneda)} ({disponibilidad})");
            }

            return Recortar(sb.ToString().TrimEnd());
        }

        // Busca productos activos por nombre y dice si hay stock o esta agotado.
        private async Task<string> BuscarProductosAsync(string termino, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(termino))
                return "Uso: /buscar nombre (ejemplo: /buscar muffin)";

            var productos = (await _productos.ObtenerActivosAsync(ct))
                .Where(SeVendeEnBase)
                .Where(p => p.Nombre?.Contains(termino, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            if (productos.Count == 0)
                return $"No encontre productos activos que coincidan con \"{termino}\".";

            string moneda = await ObtenerMonedaAsync(ct);
            var sb = new StringBuilder();
            foreach (var producto in productos)
            {
                string disponibilidad = producto.StockActual <= 0
                    ? "AGOTADO - no hay stock"
                    : $"disponible: {Cantidad(producto.StockActual)} en stock";
                sb.AppendLine($"- {producto.Nombre}: {Dinero(PrecioBase(producto), moneda)} - {disponibilidad}");
            }

            return Recortar(sb.ToString().TrimEnd());
        }

        // /stock <producto>: stock actual de un producto activo.
        private async Task<string> ConsultarStockAsync(string argumento, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(argumento))
                return "Uso: /stock <producto> (ejemplo: /stock muffin)";

            var (producto, error) = await ResolverProductoAsync(argumento, ct);
            if (producto == null)
                return error!;

            string moneda = await ObtenerMonedaAsync(ct);
            string estado = producto.StockActual <= 0
                ? "AGOTADO - no hay stock"
                : $"stock {Cantidad(producto.StockActual)}";

            return $"{producto.Nombre}: {estado} (precio {Dinero(PrecioBase(producto), moneda)})";
        }

        // /sell <producto> <cantidad>: registra la venta con el metodo de pago
        // predeterminado. VentaService valida stock y descuenta en una transaccion.
        private async Task<string> VenderAsync(string argumento, CancellationToken ct)
        {
            const string uso = "Uso: /sell <producto> <cantidad>. Ejemplo: /sell muffin 2";

            if (string.IsNullOrWhiteSpace(argumento))
                return uso;
            if (!IntentarSepararNombreYCantidad(argumento, out string nombre, out decimal cantidad))
                return "Formato incorrecto. " + uso;

            var (producto, error) = await ResolverProductoAsync(nombre, ct);
            if (producto == null)
                return error!;

            if (producto.StockActual <= 0)
                return $"No hay stock de '{producto.Nombre}'. No se registro la venta.";
            if (producto.StockActual < cantidad)
                return $"No hay suficiente stock de '{producto.Nombre}'. " +
                       $"Disponible: {Cantidad(producto.StockActual)}, pediste: {Cantidad(cantidad)}. No se registro la venta.";

            var metodoPago = await _metodosPago.ObtenerPredeterminadoAsync(ct);
            var venta = await _ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = producto.Id, Cantidad = cantidad } },
                metodoPago.Id,
                ct);

            string moneda = await ObtenerMonedaAsync(ct);
            decimal restante = producto.StockActual - cantidad;

            return $"Venta registrada (#{venta.Id}): {Cantidad(cantidad)} x {producto.Nombre} = " +
                   $"{Dinero(venta.Total, moneda)} (pago: {metodoPago.Nombre}).\n" +
                   $"Stock restante: {Cantidad(restante)}";
        }

        // /entrada <producto> <cantidad>: repone stock de una sola vez
        // (por ejemplo "20" muffins recien horneados) y deja el movimiento.
        private async Task<string> AgregarStockAsync(string argumento, CancellationToken ct)
        {
            const string uso = "Uso: /entrada <producto> <cantidad>. Ejemplo: /entrada muffin 20";

            if (string.IsNullOrWhiteSpace(argumento))
                return uso;
            if (!IntentarSepararNombreYCantidad(argumento, out string nombre, out decimal cantidad))
                return "Formato incorrecto. " + uso;

            var (producto, error) = await ResolverProductoAsync(nombre, ct);
            if (producto == null)
                return error!;

            await _inventario.RegistrarEntradaAsync(producto.Id, cantidad, "Entrada por Telegram", ct);
            decimal nuevoStock = producto.StockActual + cantidad;

            return $"Entrada registrada: +{Cantidad(cantidad)} {producto.Nombre}. " +
                   $"Stock actual: {Cantidad(nuevoStock)}";
        }

        // Busca un unico producto activo: primero nombre exacto, luego coincidencia parcial.
        private async Task<(Producto? Producto, string? Error)> ResolverProductoAsync(string nombre, CancellationToken ct)
        {
            string buscado = nombre.Trim();
            if (buscado.Length == 0)
                return (null, "Escribe el nombre del producto.");

            var productos = (await _productos.ObtenerActivosAsync(ct))
                .Where(SeVendeEnBase)
                .ToList();

            var exactos = productos
                .Where(p => string.Equals(p.Nombre?.Trim(), buscado, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (exactos.Count == 1)
                return (exactos[0], null);
            if (exactos.Count > 1)
                return (null, $"Hay varios productos que se llaman \"{buscado}\". Escribe el nombre completo.");

            var parciales = productos
                .Where(p => p.Nombre?.Contains(buscado, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();
            if (parciales.Count == 1)
                return (parciales[0], null);
            if (parciales.Count > 1)
            {
                string opciones = string.Join(", ", parciales.Select(p => p.Nombre));
                return (null, $"Hay varios productos que coinciden con \"{buscado}\": {opciones}. " +
                              "Escribe el nombre mas completo.");
            }

            return (null, $"No encontre ningun producto activo que se llame \"{buscado}\". Usa /productos para ver la lista.");
        }

        // El ultimo espacio separa la cantidad: "pudin de elote 2" -> nombre "pudin de elote", cantidad 2.
        private static bool IntentarSepararNombreYCantidad(string argumento, out string nombre, out decimal cantidad)
        {
            nombre = string.Empty;
            cantidad = 0m;

            string texto = argumento.Trim();
            int ultimoEspacio = texto.LastIndexOf(' ');
            if (ultimoEspacio <= 0)
                return false;

            nombre = texto[..ultimoEspacio].Trim();
            string textoCantidad = texto[(ultimoEspacio + 1)..].Trim().Replace(',', '.');
            if (nombre.Length == 0)
                return false;

            // Acepta "20", "1.5" o "1,5".
            if (!decimal.TryParse(textoCantidad, NumberStyles.Number, CultureInfo.InvariantCulture, out cantidad))
                return false;

            return cantidad > 0;
        }

        private async Task<string> ListarStockBajoAsync(CancellationToken ct)
        {
            var productos = await _productos.ObtenerStockBajoAsync(ct);
            if (productos.Count == 0)
                return "No hay productos con stock bajo.";

            var sb = new StringBuilder("Productos con stock bajo:\n");
            foreach (var producto in productos)
            {
                sb.AppendLine($"- {producto.Nombre}: stock {Cantidad(producto.StockActual)} / minimo {Cantidad(producto.StockMinimo)}");
            }

            return Recortar(sb.ToString().TrimEnd());
        }

        private async Task<string> ResumenAsync(string argumento, CancellationToken ct)
        {
            PeriodoResumen periodo = argumento.ToLowerInvariant() switch
            {
                "" or "dia" or "diario" => PeriodoResumen.Diario,
                "semana" or "semanal" => PeriodoResumen.Semanal,
                "mes" or "mensual" => PeriodoResumen.Mensual,
                "anio" or "anual" => PeriodoResumen.Anual,
                _ => (PeriodoResumen)(-1)
            };

            if ((int)periodo < 0)
                return "Periodo no valido. Usa: /resumen dia|semana|mes|anio";

            var resumen = await _finanzas.ObtenerResumenAsync(periodo, null, ct);
            string moneda = await ObtenerMonedaAsync(ct);
            string nombre = periodo switch
            {
                PeriodoResumen.Diario => "diario",
                PeriodoResumen.Semanal => "semanal",
                PeriodoResumen.Mensual => "mensual",
                _ => "anual"
            };

            var sb = new StringBuilder();
            sb.AppendLine($"Resumen {nombre} ({Fecha(resumen.Desde)} al {Fecha(resumen.Hasta)})");
            sb.AppendLine($"Ventas: {Dinero(resumen.TotalVentas, moneda)}");
            sb.AppendLine($"Ingresos extra: {Dinero(resumen.TotalIngresosExtra, moneda)}");
            sb.AppendLine($"Gastos: {Dinero(resumen.TotalGastos, moneda)}");
            sb.AppendLine($"Ingresos totales: {Dinero(resumen.TotalIngresos, moneda)}");
            sb.Append($"Balance: {Dinero(resumen.Balance, moneda)}");
            return sb.ToString();
        }

        private async Task<string> ListarEncargosPendientesAsync(CancellationToken ct)
        {
            var encargos = await _encargos.ObtenerTodosAsync(EstadoEncargo.Pendiente, ct);
            if (encargos.Count == 0)
                return "No hay encargos pendientes.";

            string moneda = await ObtenerMonedaAsync(ct);
            var sb = new StringBuilder("Encargos pendientes:\n");
            foreach (var encargo in encargos)
            {
                string entrega = encargo.FechaEntrega.HasValue
                    ? $"entrega {Fecha(encargo.FechaEntrega.Value)}"
                    : "sin fecha de entrega";

                sb.AppendLine(
                    $"- {encargo.Cliente}: {encargo.Descripcion} (cant. {Cantidad(encargo.Cantidad)}) " +
                    $"{Dinero(encargo.PrecioTotal, moneda)} - {entrega}");
            }

            return Recortar(sb.ToString().TrimEnd());
        }

        private async Task<string> ObtenerMonedaAsync(CancellationToken ct)
        {
            var configuracion = await _configuracionNegocio.ObtenerAsync(ct);
            return string.IsNullOrWhiteSpace(configuracion.Moneda) ? "$" : configuracion.Moneda.Trim();
        }

        private static string Dinero(decimal monto, string moneda) =>
            $"{moneda}{monto.ToString("0.00", CultureInfo.InvariantCulture)}";

        // El bot consulta y vende en la localizacion principal (Jinotepe).
        private static bool SeVendeEnBase(Producto producto)
        {
            var precio = producto.ObtenerPrecioBase();
            return precio is { Disponible: true, Precio: > 0m };
        }

        private static decimal PrecioBase(Producto producto) =>
            producto.ObtenerPrecioBase()?.Precio ?? 0m;

        private static string Cantidad(decimal cantidad) =>
            cantidad.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Fecha(DateOnly fecha) =>
            fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        // Telegram limita los mensajes a 4096 caracteres; recortamos por seguridad.
        private static string Recortar(string texto)
        {
            const int maximo = 3900;
            return texto.Length <= maximo ? texto : texto[..maximo] + "\n... (continua)";
        }
    }
}
