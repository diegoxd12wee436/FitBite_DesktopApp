using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace FitBite_DesktopApp.Infrastructure.Bot
{
    // Cliente minimo de la API HTTP de Telegram (long polling y envio de mensajes).
    // No usamos librerias externas: son solo dos endpoints.
    public class TelegramBotApi : ITelegramBotApi
    {
        private const string BaseUrl = "https://api.telegram.org";
        private const int MaxLargoMensaje = 4096;
        private readonly HttpClient _http;

        public TelegramBotApi() : this(new HttpClient { Timeout = TimeSpan.FromSeconds(90) })
        {
        }

        public TelegramBotApi(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<ActualizacionTelegram>> ObtenerActualizacionesAsync(
            string token,
            long offset,
            int timeoutSegundos,
            CancellationToken ct = default)
        {
            string url = $"{BaseUrl}/bot{token}/getUpdates" +
                         $"?offset={offset}&timeout={timeoutSegundos}&allowed_updates=%5B%22message%22%5D";

            using var respuesta = await _http.GetAsync(url, ct);
            string cuerpo = await respuesta.Content.ReadAsStringAsync(ct);
            using var documento = ParsearRespuesta(cuerpo);
            AsegurarOk(documento, respuesta.IsSuccessStatusCode);

            var actualizaciones = new List<ActualizacionTelegram>();
            if (!documento.RootElement.TryGetProperty("result", out var result) ||
                result.ValueKind != JsonValueKind.Array)
            {
                return actualizaciones;
            }

            foreach (var item in result.EnumerateArray())
            {
                if (!item.TryGetProperty("update_id", out var idElemento) ||
                    !idElemento.TryGetInt64(out long updateId))
                {
                    continue;
                }

                if (!item.TryGetProperty("message", out var mensaje) ||
                    mensaje.ValueKind != JsonValueKind.Object ||
                    !mensaje.TryGetProperty("chat", out var chat) ||
                    !chat.TryGetProperty("id", out var chatIdElemento) ||
                    !chatIdElemento.TryGetInt64(out long chatId))
                {
                    continue;
                }

                string? texto = mensaje.TryGetProperty("text", out var textoElemento) &&
                                textoElemento.ValueKind == JsonValueKind.String
                    ? textoElemento.GetString()
                    : null;

                string? usuario = null;
                if (mensaje.TryGetProperty("from", out var from) && from.ValueKind == JsonValueKind.Object)
                {
                    if (from.TryGetProperty("username", out var username) && username.ValueKind == JsonValueKind.String)
                        usuario = username.GetString();
                    else if (from.TryGetProperty("first_name", out var firstName) && firstName.ValueKind == JsonValueKind.String)
                        usuario = firstName.GetString();
                }

                actualizaciones.Add(new ActualizacionTelegram
                {
                    UpdateId = updateId,
                    ChatId = chatId,
                    Texto = texto,
                    NombreUsuario = usuario
                });
            }

            return actualizaciones;
        }

        public async Task EnviarMensajeAsync(string token, long chatId, string texto, CancellationToken ct = default)
        {
            string recortado = texto.Length > MaxLargoMensaje ? texto[..MaxLargoMensaje] : texto;
            string payload = JsonSerializer.Serialize(new { chat_id = chatId, text = recortado });
            using var contenido = new StringContent(payload, Encoding.UTF8, "application/json");

            using var respuesta = await _http.PostAsync($"{BaseUrl}/bot{token}/sendMessage", contenido, ct);
            string cuerpo = await respuesta.Content.ReadAsStringAsync(ct);
            using var documento = ParsearRespuesta(cuerpo);
            AsegurarOk(documento, respuesta.IsSuccessStatusCode);
        }

        private static JsonDocument ParsearRespuesta(string cuerpo)
        {
            try
            {
                return JsonDocument.Parse(cuerpo);
            }
            catch (JsonException)
            {
                throw new TelegramApiException("Telegram devolvio una respuesta que no se pudo leer.");
            }
        }

        private static void AsegurarOk(JsonDocument documento, bool httpOk)
        {
            bool ok = documento.RootElement.TryGetProperty("ok", out var okElemento) &&
                      okElemento.ValueKind == JsonValueKind.True;

            if (httpOk && ok)
                return;

            string descripcion = "Error desconocido";
            if (documento.RootElement.TryGetProperty("description", out var descripcionElemento) &&
                descripcionElemento.ValueKind == JsonValueKind.String)
            {
                descripcion = descripcionElemento.GetString() ?? descripcion;
            }

            throw new TelegramApiException($"Telegram respondio con error: {descripcion}");
        }
    }
}
