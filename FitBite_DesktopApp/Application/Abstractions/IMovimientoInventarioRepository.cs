using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Historial de entradas y salidas de stock (compras, ventas, mermas, etc.).
    public interface IMovimientoInventarioRepository
    {
        Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default);

        // Historial con filtros opcionales; incluye el producto para mostrarlo en pantalla.
        Task<List<MovimientoInventario>> ObtenerHistorialAsync(
            int? productoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            TipoMovimientoInventario? tipo = null,
            CancellationToken ct = default);
    }
}
