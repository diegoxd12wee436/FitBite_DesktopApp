using FitBite_DesktopApp.Application.Models;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Llamadas basicas a la API de Telegram (getUpdates y sendMessage).
    // La implementacion real vive en Infrastructure; en pruebas se usa una falsa.
    public interface ITelegramBotApi
    {
        Task<List<ActualizacionTelegram>> ObtenerActualizacionesAsync(
            string token,
            long offset,
            int timeoutSegundos,
            CancellationToken ct = default);

        Task EnviarMensajeAsync(string token, long chatId, string texto, CancellationToken ct = default);
    }
}
