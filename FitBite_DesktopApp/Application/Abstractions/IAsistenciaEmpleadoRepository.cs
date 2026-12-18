using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IAsistenciaEmpleadoRepository
    {
        Task<AsistenciaEmpleado?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<bool> ExisteEnFechaAsync(int empleadoId, DateOnly fecha, CancellationToken ct = default);
        Task<List<AsistenciaEmpleado>> ObtenerAsistenciasAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default);
        Task AgregarAsync(AsistenciaEmpleado asistencia, CancellationToken ct = default);
    }
}
