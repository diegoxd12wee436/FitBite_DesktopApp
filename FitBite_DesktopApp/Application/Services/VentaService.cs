using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Reglas de negocio de ventas: carrito -> venta + detalle + descuento de stock + movimiento.
    // Todo se guarda con un solo SaveChangesAsync, asi o se guarda todo o no se guarda nada.
    public class VentaService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public VentaService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        // Venta en la localizacion principal (la base). Se conserva para el bot de Telegram
        // y para las llamadas que no eligen region.
        public Task<Venta> VentaARealizarAsync(List<Carrito> carrito, int metodoPagoId, CancellationToken ct = default) =>
            VentaARealizarAsync(carrito, metodoPagoId, localizacionId: null, ct);

        // Venta en una localizacion concreta: usa el precio de esa region y valida
        // que cada producto este disponible alli. Si localizacionId es null usa la base.
        public async Task<Venta> VentaARealizarAsync(
            List<Carrito> carrito,
            int metodoPagoId,
            int? localizacionId,
            CancellationToken ct = default)
        {
            if (carrito == null || carrito.Count == 0)
                throw new ReglaNegocioException("No se agrego ningun producto al carrito.");

            // Si el mismo producto viene repetido en el carrito, sumamos las cantidades
            // para validar el stock una sola vez.
            var cantidades = new Dictionary<int, decimal>();
            foreach (var item in carrito)
            {
                if (item.Cantidad <= 0)
                    throw new ReglaNegocioException("La cantidad de cada producto debe ser mayor a cero.");

                cantidades[item.IdProducto] = cantidades.GetValueOrDefault(item.IdProducto) + item.Cantidad;
            }

            using var uow = _uowFactory.Create();

            // El metodo de pago sale de la tabla editable (no de un enum fijo).
            var metodoPago = await uow.MetodosPago.ObtenerPorIdAsync(metodoPagoId, ct)
                ?? throw new ReglaNegocioException("Selecciona un metodo de pago valido.");
            if (!metodoPago.Activo)
                throw new ReglaNegocioException($"El metodo de pago '{metodoPago.Nombre}' esta inactivo.");

            var localizacion = await ResolverLocalizacionAsync(uow, localizacionId, ct);

            var ahora = DateTime.Now;
            var venta = new Venta
            {
                Fecha = DateOnly.FromDateTime(ahora),
                FechaHora = ahora,
                MetodoPagoId = metodoPago.Id,
                LocalizacionId = localizacion.Id
            };

            foreach (var (productoId, cantidad) in cantidades)
            {
                var producto = await uow.Productos.ObtenerPorIdAsync(productoId, ct)
                    ?? throw new NoEncontradoException("Uno de los productos del carrito ya no existe.");

                // Primero revisamos que este activo y despues el stock, para dar un mensaje claro.
                if (!producto.Activo)
                    throw new ReglaNegocioException($"El producto '{producto.Nombre}' esta inactivo y no se puede vender.");

                var precioLocalizacion = producto.ObtenerPrecioLocalizacion(localizacion.Id);
                if (precioLocalizacion == null || !precioLocalizacion.Disponible)
                    throw new ReglaNegocioException(
                        $"El producto '{producto.Nombre}' no esta disponible en {localizacion.Nombre}.");
                if (precioLocalizacion.Precio <= 0)
                    throw new ReglaNegocioException(
                        $"El producto '{producto.Nombre}' no tiene un precio valido en {localizacion.Nombre}.");

                if (producto.StockActual < cantidad)
                    throw new StockInsuficienteException(
                        $"No hay suficiente stock de '{producto.Nombre}'. Disponible: {producto.StockActual}, pedido: {cantidad}.");

                decimal precioUnitario = precioLocalizacion.Precio;
                decimal subtotal = Math.Round(precioUnitario * cantidad, 2, MidpointRounding.AwayFromZero);

                venta.Detalles.Add(new DetalleVenta
                {
                    ProductoId = producto.Id,
                    Cantidad = cantidad,
                    PrecioUnitario = precioUnitario,
                    SubTotal = subtotal
                });

                producto.StockActual -= cantidad;

                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    Tipo = TipoMovimientoInventario.Salida,
                    Cantidad = cantidad,
                    Motivo = $"Venta de {producto.Nombre} en {localizacion.Nombre}",
                    ProductoId = producto.Id
                }, ct);

                venta.Total += subtotal;
            }

            await uow.Ventas.AgregarAsync(venta, ct);
            await uow.SaveChangesAsync(ct);
            return venta;
        }

        // Anular devuelve el stock de cada producto y deja el movimiento de entrada.
        public async Task AnularVentaAsync(int ventaId, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var venta = await uow.Ventas.ObtenerPorIdConDetallesAsync(ventaId, ct)
                ?? throw new NoEncontradoException("No se encontro la venta que quieres anular.");

            if (venta.Anulada)
                throw new ReglaNegocioException("La venta ya fue anulada.");

            venta.Anulada = true;

            foreach (var detalle in venta.Detalles)
            {
                var producto = await uow.Productos.ObtenerPorIdAsync(detalle.ProductoId, ct)
                    ?? throw new NoEncontradoException("No se encontro el producto para devolver el stock.");

                producto.StockActual += detalle.Cantidad;

                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    Tipo = TipoMovimientoInventario.Entrada,
                    Cantidad = detalle.Cantidad,
                    Motivo = $"Anulacion de venta #{venta.Id}",
                    ProductoId = producto.Id
                }, ct);
            }

            await uow.SaveChangesAsync(ct);
        }

        public async Task<List<Venta>> ObtenerPorFechaAsync(DateOnly fecha, bool incluirAnuladas = false, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Ventas.ObtenerPorFechaAsync(fecha, incluirAnuladas, ct);
        }

        private static async Task<Localizacion> ResolverLocalizacionAsync(
            IUnitOfWork uow,
            int? localizacionId,
            CancellationToken ct)
        {
            Localizacion? localizacion;
            if (localizacionId.HasValue)
            {
                localizacion = await uow.Localizaciones.ObtenerPorIdAsync(localizacionId.Value, ct)
                    ?? throw new ReglaNegocioException("La localizacion seleccionada no existe.");
                if (!localizacion.Activa)
                    throw new ReglaNegocioException($"La localizacion '{localizacion.Nombre}' esta inactiva.");
            }
            else
            {
                localizacion = await uow.Localizaciones.ObtenerBaseAsync(ct)
                    ?? throw new ReglaNegocioException("No hay una localizacion principal configurada.");
            }

            return localizacion;
        }
    }
}
