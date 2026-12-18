using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Entradas, salidas y ajustes manuales de inventario.
    // Cada cambio de stock deja su movimiento para que el historial cuadre.
    public class InventarioService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public InventarioService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<MovimientoInventario> RegistrarEntradaAsync(
            int productoId,
            decimal cantidad,
            string? motivo = null,
            CancellationToken ct = default)
        {
            ValidarCantidad(cantidad);

            using var uow = _uowFactory.Create();
            var producto = await ObtenerProductoAsync(uow, productoId, ct);

            producto.StockActual += cantidad;

            return await GuardarMovimientoAsync(
                uow,
                producto,
                TipoMovimientoInventario.Entrada,
                cantidad,
                NormalizarMotivo(motivo, "Entrada de inventario"),
                ct);
        }

        // Salida manual por merma, regalo, error de conteo, etc.
        public async Task<MovimientoInventario> RegistrarSalidaAsync(
            int productoId,
            decimal cantidad,
            string? motivo = null,
            CancellationToken ct = default)
        {
            ValidarCantidad(cantidad);

            using var uow = _uowFactory.Create();
            var producto = await ObtenerProductoAsync(uow, productoId, ct);

            if (producto.StockActual < cantidad)
                throw new StockInsuficienteException(
                    $"No hay suficiente stock de '{producto.Nombre}'. Disponible: {producto.StockActual}, solicitado: {cantidad}.");

            producto.StockActual -= cantidad;

            return await GuardarMovimientoAsync(
                uow,
                producto,
                TipoMovimientoInventario.Salida,
                cantidad,
                NormalizarMotivo(motivo, "Salida de inventario"),
                ct);
        }

        // Ajuste a un conteo fisico: el movimiento guarda la diferencia (entrada o salida).
        public async Task<MovimientoInventario> AjustarStockAsync(
            int productoId,
            decimal nuevoStock,
            string? motivo = null,
            CancellationToken ct = default)
        {
            if (nuevoStock < 0)
                throw new ReglaNegocioException("El stock no puede ser negativo.");

            using var uow = _uowFactory.Create();
            var producto = await ObtenerProductoAsync(uow, productoId, ct);

            decimal diferencia = nuevoStock - producto.StockActual;
            if (diferencia == 0)
                throw new ReglaNegocioException($"El stock de '{producto.Nombre}' ya es {nuevoStock}.");

            producto.StockActual = nuevoStock;

            return await GuardarMovimientoAsync(
                uow,
                producto,
                diferencia > 0 ? TipoMovimientoInventario.Entrada : TipoMovimientoInventario.Salida,
                Math.Abs(diferencia),
                NormalizarMotivo(motivo, "Ajuste de inventario"),
                ct);
        }

        public async Task<List<MovimientoInventario>> ObtenerHistorialAsync(
            int? productoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            TipoMovimientoInventario? tipo = null,
            CancellationToken ct = default)
        {
            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
                throw new ReglaNegocioException("La fecha inicial no puede ser mayor que la final.");
            if (tipo.HasValue && !Enum.IsDefined(tipo.Value))
                throw new ReglaNegocioException("El tipo de movimiento no es valido.");

            using var uow = _uowFactory.Create();
            return await uow.MovimientosInventario.ObtenerHistorialAsync(productoId, desde, hasta, tipo, ct);
        }

        private static async Task<Producto> ObtenerProductoAsync(IUnitOfWork uow, int productoId, CancellationToken ct)
        {
            return await uow.Productos.ObtenerPorIdAsync(productoId, ct)
                ?? throw new NoEncontradoException("No se encontro el producto para actualizar su stock.");
        }

        private static async Task<MovimientoInventario> GuardarMovimientoAsync(
            IUnitOfWork uow,
            Producto producto,
            TipoMovimientoInventario tipo,
            decimal cantidad,
            string motivo,
            CancellationToken ct)
        {
            var movimiento = new MovimientoInventario
            {
                Tipo = tipo,
                Cantidad = cantidad,
                Motivo = motivo,
                ProductoId = producto.Id
            };

            await uow.MovimientosInventario.AgregarAsync(movimiento, ct);
            await uow.SaveChangesAsync(ct);
            return movimiento;
        }

        private static void ValidarCantidad(decimal cantidad)
        {
            if (cantidad <= 0)
                throw new ReglaNegocioException("La cantidad debe ser mayor a cero.");
        }

        private static string NormalizarMotivo(string? motivo, string porDefecto)
        {
            return string.IsNullOrWhiteSpace(motivo) ? porDefecto : motivo.Trim();
        }
    }
}
