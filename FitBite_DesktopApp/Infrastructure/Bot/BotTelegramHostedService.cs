using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FitBite_DesktopApp.Infrastructure.Bot
{
    // Corre el bot en segundo plano con long polling.
    // Si no hay configuracion o el token esta vacio, solo revisa el archivo cada minuto
    // (no usa red ni escribe errores).
    public class BotTelegramHostedService : BackgroundService
    {
        private static readonly TimeSpan EsperaSinConfigurar = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan EsperaTrasError = TimeSpan.FromSeconds(10);

        private readonly IConfiguracionTelegramStore _store;
        private readonly ITelegramBotApi _api;
        private readonly TelegramBotService _bot;
        private readonly ILogger<BotTelegramHostedService> _logger;

        private long _offset;
        private string? _tokenAnterior;
        private bool _avisadoSinConfigurar;

        public BotTelegramHostedService(
            IConfiguracionTelegramStore store,
            ITelegramBotApi api,
            TelegramBotService bot,
            ILogger<BotTelegramHostedService> logger)
        {
            _store = store;
            _api = api;
            _bot = bot;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConfiguracionTelegram? configuracion;
                try
                {
                    configuracion = await _store.ObtenerAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo leer la configuracion del bot de Telegram.");
                    if (!await EsperarAsync(EsperaSinConfigurar, stoppingToken))
                        break;
                    continue;
                }

                bool configurado = configuracion != null &&
                                   configuracion.Activo &&
                                   !string.IsNullOrWhiteSpace(configuracion.Token) &&
                                   configuracion.ChatsPermitidos is { Count: > 0 };

                if (!configurado)
                {
                    if (!_avisadoSinConfigurar)
                    {
                        _logger.LogInformation(
                            "Bot de Telegram inactivo o sin configurar (telegram.json). Se revisara cada minuto.");
                        _avisadoSinConfigurar = true;
                    }

                    if (!await EsperarAsync(EsperaSinConfigurar, stoppingToken))
                        break;
                    continue;
                }

                _avisadoSinConfigurar = false;
                string token = configuracion!.Token.Trim();

                // Si cambian el token en el archivo, reiniciamos el offset del long polling.
                if (_tokenAnterior != token)
                {
                    _tokenAnterior = token;
                    _offset = 0;
                }

                try
                {
                    var actualizaciones = await _api.ObtenerActualizacionesAsync(token, _offset, 30, stoppingToken);
                    foreach (var actualizacion in actualizaciones)
                    {
                        _offset = Math.Max(_offset, actualizacion.UpdateId + 1);
                        await _bot.ProcesarActualizacionAsync(configuracion, actualizacion, stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Red caida, token invalido o error temporal: se registra y se reintenta.
                    _logger.LogError(ex, "Error en el bot de Telegram. Se reintentara en unos segundos.");
                    if (!await EsperarAsync(EsperaTrasError, stoppingToken))
                        break;
                }
            }
        }

        private static async Task<bool> EsperarAsync(TimeSpan tiempo, CancellationToken ct)
        {
            try
            {
                await Task.Delay(tiempo, ct);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}
