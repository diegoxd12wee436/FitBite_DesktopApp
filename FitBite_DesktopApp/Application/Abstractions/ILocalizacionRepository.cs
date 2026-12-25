using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Acceso a datos de las localizaciones (regiones) del negocio.
    public interface ILocalizacionRepository
    {
        Task<List<Localizacion>> ObtenerTodasAsync(bool soloActivas, CancellationToken ct = default);
        Task<Localizacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<Localizacion?> ObtenerBaseAsync(CancellationToken ct = default);
        Task AgregarAsync(Localizacion localizacion, CancellationToken ct = default);
    }
}
