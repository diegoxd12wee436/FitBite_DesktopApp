using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class LocalizacionRepository : ILocalizacionRepository
    {
        private readonly FitBiteDBContext _db;

        public LocalizacionRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public async Task<List<Localizacion>> ObtenerTodasAsync(bool soloActivas, CancellationToken ct = default)
        {
            var query = _db.Localizaciones.AsNoTracking();
            if (soloActivas)
                query = query.Where(l => l.Activa);

            return await query
                .OrderByDescending(l => l.EsBase)
                .ThenBy(l => l.Nombre)
                .ToListAsync(ct);
        }

        // Rastreado: los servicios lo modifican (renombrar, activar, base).
        public Task<Localizacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.Localizaciones.FirstOrDefaultAsync(l => l.Id == id, ct);

        public Task<Localizacion?> ObtenerBaseAsync(CancellationToken ct = default) =>
            _db.Localizaciones.FirstOrDefaultAsync(l => l.EsBase, ct);

        public async Task AgregarAsync(Localizacion localizacion, CancellationToken ct = default) =>
            await _db.Localizaciones.AddAsync(localizacion, ct);
    }
}
