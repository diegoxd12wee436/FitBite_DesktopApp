using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class EncargoRepository : IEncargoRepository
    {
        private readonly FitBiteDBContext _db;

        public EncargoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        // Rastreado: el servicio cambia el estado y guarda.
        public Task<Encargo?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.Encargos.FirstOrDefaultAsync(e => e.Id == id, ct);

        public Task<List<Encargo>> ObtenerTodosAsync(EstadoEncargo? estado = null, CancellationToken ct = default)
        {
            var query = _db.Encargos.AsNoTracking().AsQueryable();
            if (estado.HasValue)
                query = query.Where(e => e.Estado == estado.Value);

            // Pendientes primero (0), luego entregados y al final cancelados.
            return query
                .OrderBy(e => e.Estado)
                .ThenByDescending(e => e.FechaPedido)
                .ThenByDescending(e => e.Id)
                .ToListAsync(ct);
        }

        public async Task AgregarAsync(Encargo encargo, CancellationToken ct = default) =>
            await _db.Encargos.AddAsync(encargo, ct);
    }
}
