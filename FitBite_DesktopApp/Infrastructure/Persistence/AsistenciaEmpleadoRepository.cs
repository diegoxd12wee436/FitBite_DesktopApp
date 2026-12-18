using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class AsistenciaEmpleadoRepository : IAsistenciaEmpleadoRepository
    {
        private readonly FitBiteDBContext _db;

        public AsistenciaEmpleadoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        // Rastreado: el servicio registra la hora de salida y guarda.
        public Task<AsistenciaEmpleado?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.AsistenciasEmpleados.FirstOrDefaultAsync(a => a.Id == id, ct);

        public Task<bool> ExisteEnFechaAsync(int empleadoId, DateOnly fecha, CancellationToken ct = default) =>
            _db.AsistenciasEmpleados.AnyAsync(a => a.EmpleadoId == empleadoId && a.Fecha == fecha, ct);

        public Task<List<AsistenciaEmpleado>> ObtenerAsistenciasAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default)
        {
            var query = _db.AsistenciasEmpleados.AsNoTracking()
                .Include(a => a.Empleado)
                .AsQueryable();

            if (empleadoId.HasValue)
                query = query.Where(a => a.EmpleadoId == empleadoId.Value);
            if (desde.HasValue)
                query = query.Where(a => a.Fecha >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(a => a.Fecha <= hasta.Value);

            return query.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id).ToListAsync(ct);
        }

        public async Task AgregarAsync(AsistenciaEmpleado asistencia, CancellationToken ct = default) =>
            await _db.AsistenciasEmpleados.AddAsync(asistencia, ct);
    }
}
