using FitBite_DesktopApp.Application.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FitBite_DesktopApp.Infrastructure.Respaldos
{
    // Revisa cada hora si falta el respaldo del dia. Como el primer chequeo es al
    // abrir la app, basta con tenerla abierta un momento para que quede el respaldo.
    public class RespaldoAutomaticoHostedService : BackgroundService
    {
        private readonly RespaldoService _respaldos;
        private readonly ILogger<RespaldoAutomaticoHostedService> _logger;
        private readonly TimeSpan _intervalo;

        public RespaldoAutomaticoHostedService(
            RespaldoService respaldos,
            ILogger<RespaldoAutomaticoHostedService> logger)
            : this(respaldos, logger, TimeSpan.FromHours(1))
        {
        }

        public RespaldoAutomaticoHostedService(
            RespaldoService respaldos,
            ILogger<RespaldoAutomaticoHostedService> logger,
            TimeSpan intervalo)
        {
            _respaldos = respaldos;
            _logger = logger;
            _intervalo = intervalo;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    string? ruta = await _respaldos.RespaldarSiCorrespondeAsync(stoppingToken);
                    if (ruta != null)
                        _logger.LogInformation("Respaldo automatico diario creado: {Ruta}", ruta);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Un error al respaldar no debe tumbar la app; se reintenta en el siguiente ciclo.
                    _logger.LogError(ex, "Fallo el respaldo automatico");
                }

                try
                {
                    await Task.Delay(_intervalo, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
