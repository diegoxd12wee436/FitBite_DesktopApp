using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Historial de entradas y salidas de stock (compras, ventas, mermas, etc.).
    public interface IMovimientoInventarioRepository
    {
        Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default);
    }
}
