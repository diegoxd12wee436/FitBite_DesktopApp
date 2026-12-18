using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class EmpleadoRepository : IEmpleadoRepository
    {
        private readonly FitBiteDBContext _db;

        public EmpleadoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public Task<List<Empleado>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default)
        {
            var query = _db.Empleados.AsNoTracking().AsQueryable();
            if (soloActivos)
                query = query.Where(e => e.Activo);

            return query.OrderBy(e => e.Nombre).ToListAsync(ct);
        }

        // Rastreado: el servicio lo modifica y luego guarda.
        public Task<Empleado?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.Empleados.FirstOrDefaultAsync(e => e.Id == id, ct);

        public async Task AgregarAsync(Empleado empleado, CancellationToken ct = default) =>
            await _db.Empleados.AddAsync(empleado, ct);
    }
}
