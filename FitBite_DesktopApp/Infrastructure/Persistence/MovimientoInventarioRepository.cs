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
    }
}
