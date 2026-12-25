using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class PagoEmpleadoRepository : IPagoEmpleadoRepository
    {
        private readonly FitBiteDBContext _db;

        public PagoEmpleadoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public Task<List<PagoEmpleado>> ObtenerPagosAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default)
        {
            var query = _db.PagosEmpleados.AsNoTracking()
                .Include(p => p.Empleado)
                .AsQueryable();

            if (empleadoId.HasValue)
                query = query.Where(p => p.EmpleadoId == empleadoId.Value);
            if (desde.HasValue)
                query = query.Where(p => p.Fecha >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(p => p.Fecha <= hasta.Value);

            return query.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id).ToListAsync(ct);
        }

        public async Task AgregarAsync(PagoEmpleado pago, CancellationToken ct = default) =>
            await _db.PagosEmpleados.AddAsync(pago, ct);
    }
}
