using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Models;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;

namespace FitBite_DesktopApp.Infrastructure.Bot
{
    // Guarda la configuracion del bot en un JSON fuera del repositorio:
    // %LocalAppData%\Fitbite\telegram.json. El token nunca se escribe en la base ni en git.
    public class ArchivoConfiguracionTelegramStore : IConfiguracionTelegramStore
    {
        private static readonly JsonSerializerOptions Opciones = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private readonly string _ruta;
        private readonly ILogger<ArchivoConfiguracionTelegramStore> _logger;

        public ArchivoConfiguracionTelegramStore(string ruta, ILogger<ArchivoConfiguracionTelegramStore> logger)
        {
            _ruta = ruta;
            _logger = logger;
        }

        public static string RutaPorDefecto() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fitbite",
                "telegram.json");

        public async Task<ConfiguracionTelegram?> ObtenerAsync(CancellationToken ct = default)
        {
            if (!File.Exists(_ruta))
                return null;

            try
            {
                string json = await File.ReadAllTextAsync(_ruta, ct);
                return JsonSerializer.Deserialize<ConfiguracionTelegram>(json, Opciones);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "El archivo de configuracion del bot no tiene JSON valido: {Ruta}", _ruta);
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "No se pudo leer la configuracion del bot: {Ruta}", _ruta);
                return null;
            }
        }

        public async Task GuardarAsync(ConfiguracionTelegram configuracion, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(configuracion);

            string? carpeta = Path.GetDirectoryName(_ruta);
            if (!string.IsNullOrWhiteSpace(carpeta))
                Directory.CreateDirectory(carpeta);

            string json = JsonSerializer.Serialize(configuracion, Opciones);
            await File.WriteAllTextAsync(_ruta, json, ct);
        }
    }
}
