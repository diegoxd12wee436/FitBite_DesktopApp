using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class MovimientoInventarioRepository : IMovimientoInventarioRepository
    {
        private readonly FitBiteDBContext _db;

        public MovimientoInventarioRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public async Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default) =>
            await _db.MovimientosInventario.AddAsync(movimiento, ct);

        public Task<List<MovimientoInventario>> ObtenerHistorialAsync(
            int? productoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            TipoMovimientoInventario? tipo = null,
            CancellationToken ct = default)
        {
            var query = _db.MovimientosInventario.AsNoTracking()
                .Include(m => m.Producto)
                .AsQueryable();

            if (productoId.HasValue)
                query = query.Where(m => m.ProductoId == productoId.Value);
            if (desde.HasValue)
                query = query.Where(m => m.Fecha >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(m => m.Fecha <= hasta.Value);
            if (tipo.HasValue)
                query = query.Where(m => m.Tipo == tipo.Value);

            return query.OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id).ToListAsync(ct);
        }
    }
}
