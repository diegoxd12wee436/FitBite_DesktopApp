using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IVentaRepository
    {
        Task AgregarAsync(Venta venta, CancellationToken ct = default);
        Task<Venta?> ObtenerPorIdConDetallesAsync(int id, CancellationToken ct = default);
        Task<List<Venta>> ObtenerPorFechaAsync(DateOnly fecha, bool incluirAnuladas, CancellationToken ct = default);
        Task<List<Venta>> ObtenerEnRangoAsync(DateOnly desde, DateOnly hasta, bool incluirAnuladas, CancellationToken ct = default);
    }
}
