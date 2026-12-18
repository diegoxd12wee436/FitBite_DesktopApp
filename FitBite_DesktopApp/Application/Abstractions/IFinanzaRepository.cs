using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Movimientos manuales de dinero (gastos e ingresos extra).
    public interface IFinanzaRepository
    {
        Task AgregarAsync(Finanza finanza, CancellationToken ct = default);
        Task<List<Finanza>> ObtenerTodosAsync(CancellationToken ct = default);
        Task<List<Finanza>> ObtenerEnRangoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
    }
}
