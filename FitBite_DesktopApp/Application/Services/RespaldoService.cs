using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using Microsoft.Extensions.Logging;
using System.IO;

namespace FitBite_DesktopApp.Application.Services
{
    // Respaldos de la base de datos SQLite.
    // Se guarda un respaldo al dia (automatico al abrir la app) y se conservan los ultimos 30.
    public class RespaldoService
    {
        public const int MaxRespaldos = 30;

        private readonly IUnitOfWorkFactory _uowFactory;
        private readonly IAlmacenRespaldos _almacen;
        private readonly ILogger<RespaldoService> _logger;

        public RespaldoService(
            IUnitOfWorkFactory uowFactory,
            IAlmacenRespaldos almacen,
            ILogger<RespaldoService> logger)
        {
            _uowFactory = uowFactory;
            _almacen = almacen;
            _logger = logger;
        }

        // Revisa si ya hay respaldo de hoy; si no, lo crea. Devuelve null cuando ya existia.
        public async Task<string?> RespaldarSiCorrespondeAsync(CancellationToken ct = default)
        {
            string carpeta = await ObtenerCarpetaRespaldosAsync(ct);
            string prefijoHoy = $"fitbite_{DateTime.Now:yyyyMMdd}_";
            var existentes = await _almacen.ListarRespaldosAsync(carpeta, ct);

            if (existentes.Any(r => Path.GetFileName(r).StartsWith(prefijoHoy, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            return await CrearRespaldoEnCarpetaAsync(carpeta, ct);
        }

        // Respaldo manual (aunque ya exista el de hoy).
        public async Task<string> CrearRespaldoAsync(CancellationToken ct = default)
        {
            string carpeta = await ObtenerCarpetaRespaldosAsync(ct);
            return await CrearRespaldoEnCarpetaAsync(carpeta, ct);
        }

        private async Task<string> CrearRespaldoEnCarpetaAsync(string carpeta, CancellationToken ct)
        {
            if (!_almacen.BaseDatosExiste)
                throw new ReglaNegocioException("No hay una base de datos para respaldar.");

            var ahora = DateTime.Now;
            string baseNombre = $"fitbite_{ahora:yyyyMMdd_HHmmss}_{ahora:fff}";
            var existentes = await _almacen.ListarRespaldosAsync(carpeta, ct);
            string nombre = $"{baseNombre}.db";
            int intento = 1;

            // Evita sobrescribir si se hacen dos respaldos en el mismo milisegundo.
            while (existentes.Any(r => string.Equals(Path.GetFileName(r), nombre, StringComparison.OrdinalIgnoreCase)))
            {
                nombre = $"{baseNombre}_{intento++}.db";
            }

            string ruta = await _almacen.CrearCopiaAsync(carpeta, nombre, ct);
            _logger.LogInformation("Respaldo creado en {Ruta}", ruta);

            await LimpiarRespaldosViejosAsync(carpeta, ct);
            return ruta;
        }

        private async Task LimpiarRespaldosViejosAsync(string carpeta, CancellationToken ct)
        {
            var respaldos = await _almacen.ListarRespaldosAsync(carpeta, ct);
            foreach (string viejo in respaldos.Skip(MaxRespaldos))
            {
                try
                {
                    await _almacen.EliminarAsync(viejo, ct);
                    _logger.LogInformation("Respaldo viejo eliminado: {Ruta}", viejo);
                }
                catch (Exception ex)
                {
                    // Si un archivo no se puede borrar (ej. abierto), no se pierde el respaldo nuevo.
                    _logger.LogWarning(ex, "No se pudo eliminar el respaldo viejo {Ruta}", viejo);
                }
            }
        }

        private async Task<string> ObtenerCarpetaRespaldosAsync(CancellationToken ct)
        {
            using var uow = _uowFactory.Create();
            var configuracion = await uow.ConfiguracionNegocio.ObtenerAsync(ct);
            string? ruta = configuracion?.RutaRespaldo;

            return string.IsNullOrWhiteSpace(ruta)
                ? _almacen.CarpetaRespaldosPorDefecto
                : ruta.Trim();
        }
    }
}
