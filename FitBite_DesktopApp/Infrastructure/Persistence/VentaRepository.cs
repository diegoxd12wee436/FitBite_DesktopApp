using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class VentaRepository : IVentaRepository
    {
        private readonly FitBiteDBContext _db;

        public VentaRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public async Task AgregarAsync(Venta venta, CancellationToken ct = default) =>
            await _db.Ventas.AddAsync(venta, ct);

        public Task<Venta?> ObtenerPorIdConDetallesAsync(int id, CancellationToken ct = default) =>
            _db.Ventas.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.Id == id, ct);

        public async Task<List<Venta>> ObtenerPorFechaAsync(DateOnly fecha, bool incluirAnuladas, CancellationToken ct = default)
        {
            var query = _db.Ventas.AsNoTracking()
                .Include(v => v.MetodoPago)
                .Include(v => v.Localizacion)
                .Include(v => v.Detalles)
                .Where(v => v.Fecha == fecha);

            if (!incluirAnuladas)
            {
                query = query.Where(v => !v.Anulada);
            }

            return await query.OrderByDescending(v => v.Id).ToListAsync(ct);
        }

        // Rango inclusivo de fechas para reportes por periodo.
        public async Task<List<Venta>> ObtenerEnRangoAsync(DateOnly desde, DateOnly hasta, bool incluirAnuladas, CancellationToken ct = default)
        {
            var query = _db.Ventas.AsNoTracking()
                .Where(v => v.Fecha >= desde && v.Fecha <= hasta);

            if (!incluirAnuladas)
            {
                query = query.Where(v => !v.Anulada);
            }

            return await query.OrderBy(v => v.Fecha).ThenBy(v => v.FechaHora).ToListAsync(ct);
        }
    }
}
