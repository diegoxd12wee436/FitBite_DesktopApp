using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class ConfiguracionNegocioRepository : IConfiguracionNegocioRepository
    {
        private readonly FitBiteDBContext _db;

        public ConfiguracionNegocioRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken ct = default) =>
            _db.ConfiguracionNegocio.FirstOrDefaultAsync(ct);

        public async Task AgregarAsync(ConfiguracionNegocio configuracion, CancellationToken ct = default) =>
            await _db.ConfiguracionNegocio.AddAsync(configuracion, ct);
    }
}
