using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class FinanzaRepository : IFinanzaRepository
    {
        private readonly FitBiteDBContext _db;

        public FinanzaRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public async Task AgregarAsync(Finanza finanza, CancellationToken ct = default) =>
            await _db.Finanzas.AddAsync(finanza, ct);

        public Task<List<Finanza>> ObtenerTodosAsync(CancellationToken ct = default) =>
            _db.Finanzas.AsNoTracking()
                .Include(f => f.CategoriaFinanza)
                .OrderByDescending(f => f.Fecha)
                .ThenByDescending(f => f.Id)
                .ToListAsync(ct);

        public Task<List<Finanza>> ObtenerEnRangoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default) =>
            _db.Finanzas.AsNoTracking()
                .Include(f => f.CategoriaFinanza)
                .Where(f => f.Fecha >= desde && f.Fecha <= hasta)
                .OrderByDescending(f => f.Fecha)
                .ThenByDescending(f => f.Id)
                .ToListAsync(ct);
    }
}
