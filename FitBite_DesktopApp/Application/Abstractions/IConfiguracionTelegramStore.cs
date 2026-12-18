using FitBite_DesktopApp.Application.Models;

namespace FitBite_DesktopApp.Application.Abstractions
{
    public interface IConfiguracionTelegramStore
    {
        Task<ConfiguracionTelegram?> ObtenerAsync(CancellationToken ct = default);
        Task GuardarAsync(ConfiguracionTelegram configuracion, CancellationToken ct = default);
    }
}
