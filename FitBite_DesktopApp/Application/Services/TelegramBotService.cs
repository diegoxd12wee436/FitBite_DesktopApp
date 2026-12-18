using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Domain;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;

namespace FitBite_DesktopApp.Application.Services
{
    // Logica del bot de Telegram: valida la lista blanca y responde consultas
    // usando los mismos servicios del negocio (productos, finanzas y encargos).
    public class TelegramBotService
    {
        private readonly ITelegramBotApi _api;
        private readonly ProductoService _productos;
        private readonly FinanzaService _finanzas;
        private readonly EncargoService _encargos;
        private readonly ConfiguracionNegocioService _configuracionNegocio;
        private readonly ILogger<TelegramBotService> _logger;

        public TelegramBotService(
            ITelegramBotApi api,
            ProductoService productos,
            FinanzaService finanzas,
            EncargoService encargos,
            ConfiguracionNegocioService configuracionNegocio,
            ILogger<TelegramBotService> logger)
        {
            _api = api;
            _productos = productos;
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
                return "Soy el bot de FitBite. Escribe /ayuda para ver los comandos disponibles.";

            string[] partes = texto.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            string comando = partes[0].ToLowerInvariant();

            // Permite "/resumen@MiBot" cuando el bot esta en grupos.
            int arroba = comando.IndexOf('@');
            if (arroba >= 0)
                comando = comando[..arroba];

            string argumento = partes.Length > 1 ? partes[1].Trim() : string.Empty;

            return comando switch
            {
                "/start" or "/ayuda" => Ayuda(),
                "/productos" => await ListarProductosAsync(ct),
                "/buscar" => await BuscarProductosAsync(argumento, ct),
                "/stockbajo" => await ListarStockBajoAsync(ct),
                "/resumen" => await ResumenAsync(argumento, ct),
                "/encargos" => await ListarEncargosPendientesAsync(ct),
                _ => "No conozco ese comando. Escribe /ayuda para ver las opciones."
            };
        }

        private static string Ayuda() =>
            "Hola, soy el bot de FitBite.\n" +
            "Comandos disponibles:\n" +
            "/productos - Productos activos con precio y stock\n" +
            "/buscar nombre - Dice si un producto hay stock (ej. /buscar muffin)\n" +
            "/stockbajo - Productos con stock bajo\n" +
            "/resumen [dia|semana|mes|anio] - Resumen de finanzas (por defecto dia)\n" +
            "/encargos - Encargos pendientes\n" +
            "/ayuda - Ver esta ayuda";

        private async Task<string> ListarProductosAsync(CancellationToken ct)
        {
            // Se consulta la base en vivo en cada comando: los productos nuevos
            // o con stock recien cambiado aparecen sin reiniciar el bot.
            var productos = await _productos.ObtenerActivosAsync(ct);
            if (productos.Count == 0)
                return "No hay productos activos.";

            string moneda = await ObtenerMonedaAsync(ct);
            var sb = new StringBuilder("Productos activos:\n");
            foreach (var producto in productos)
            {
                string disponibilidad = producto.StockActual <= 0
                    ? "AGOTADO - no hay stock"
                    : $"stock {Cantidad(producto.StockActual)}";
                sb.AppendLine($"- {producto.Nombre}: {Dinero(producto.PrecioVenta, moneda)} ({disponibilidad})");
            }

            return Recortar(sb.ToString().TrimEnd());
        }

        // Busca productos activos por nombre y dice si hay stock o esta agotado.
        private async Task<string> BuscarProductosAsync(string termino, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(termino))
                return "Uso: /buscar nombre (ejemplo: /buscar muffin)";

            var productos = await _productos.ObtenerActivosAsync(ct);
            var coincidencias = productos
                .Where(p => p.Nombre?.Contains(termino, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            if (coincidencias.Count == 0)
                return $"No encontre productos activos que coincidan con \"{termino}\".";

            string moneda = await ObtenerMonedaAsync(ct);
            var sb = new StringBuilder();
            foreach (var producto in coincidencias)
            {
                string disponibilidad = producto.StockActual <= 0
                    ? "AGOTADO - no hay stock"
                    : $"disponible: {Cantidad(producto.StockActual)} en stock";
                sb.AppendLine($"- {producto.Nombre}: {Dinero(producto.PrecioVenta, moneda)} - {disponibilidad}");
            }

            return Recortar(sb.ToString().TrimEnd());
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
