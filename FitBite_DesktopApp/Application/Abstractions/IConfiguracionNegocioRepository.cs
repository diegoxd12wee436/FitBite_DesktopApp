using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Datos generales del negocio (una sola fila en la tabla).
    public interface IConfiguracionNegocioRepository
    {
        Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken ct = default);
        Task AgregarAsync(ConfiguracionNegocio configuracion, CancellationToken ct = default);
    }
}
