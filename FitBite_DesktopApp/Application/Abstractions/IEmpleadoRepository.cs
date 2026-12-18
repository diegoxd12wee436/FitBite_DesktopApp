using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IEmpleadoRepository
    {
        Task<List<Empleado>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default);
        Task<Empleado?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task AgregarAsync(Empleado empleado, CancellationToken ct = default);
    }
}
