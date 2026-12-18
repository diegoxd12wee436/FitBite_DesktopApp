using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IEncargoRepository
    {
        Task<Encargo?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<List<Encargo>> ObtenerTodosAsync(EstadoEncargo? estado = null, CancellationToken ct = default);
        Task AgregarAsync(Encargo encargo, CancellationToken ct = default);
    }
}
