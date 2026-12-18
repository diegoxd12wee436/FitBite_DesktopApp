using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IPagoEmpleadoRepository
    {
        Task<List<PagoEmpleado>> ObtenerPagosAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default);
        Task AgregarAsync(PagoEmpleado pago, CancellationToken ct = default);
    }
}
