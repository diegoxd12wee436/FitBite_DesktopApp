using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Nombre del negocio, moneda, logo y carpeta de respaldos.
    public class ConfiguracionNegocioService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public ConfiguracionNegocioService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<ConfiguracionNegocio> ObtenerAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var configuracion = await uow.ConfiguracionNegocio.ObtenerAsync(ct);
            if (configuracion != null)
                return configuracion;

            // Si por alguna razon falta la fila, creamos la configuracion por defecto.
            configuracion = new ConfiguracionNegocio();
            await uow.ConfiguracionNegocio.AgregarAsync(configuracion, ct);
            await uow.SaveChangesAsync(ct);
            return configuracion;
        }

        public async Task GuardarAsync(ConfiguracionNegocio configuracion, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(configuracion);

            if (string.IsNullOrWhiteSpace(configuracion.NombreNegocio))
                throw new ReglaNegocioException("El nombre del negocio es obligatorio.");
            if (string.IsNullOrWhiteSpace(configuracion.Moneda))
                throw new ReglaNegocioException("La moneda es obligatoria.");

            using var uow = _uowFactory.Create();
            var actual = await uow.ConfiguracionNegocio.ObtenerAsync(ct);

            if (actual == null)
            {
                configuracion.Id = 1;
                configuracion.NombreNegocio = configuracion.NombreNegocio.Trim();
                configuracion.Moneda = configuracion.Moneda.Trim();
                await uow.ConfiguracionNegocio.AgregarAsync(configuracion, ct);
            }
            else
            {
                actual.NombreNegocio = configuracion.NombreNegocio.Trim();
                actual.Moneda = configuracion.Moneda.Trim();
                actual.Logo = configuracion.Logo;
                actual.RutaRespaldo = configuracion.RutaRespaldo;
            }

            await uow.SaveChangesAsync(ct);
        }
    }
}
