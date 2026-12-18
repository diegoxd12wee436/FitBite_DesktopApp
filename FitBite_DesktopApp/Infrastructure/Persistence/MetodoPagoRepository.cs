using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class MetodoPagoRepository : IMetodoPagoRepository
    {
        private readonly FitBiteDBContext _db;

        public MetodoPagoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        // El predeterminado (Efectivo) aparece primero para que la UI lo muestre arriba.
        public Task<List<MetodoPago>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default)
        {
            var query = _db.MetodosPago.AsNoTracking().AsQueryable();
            if (soloActivos)
            {
                query = query.Where(m => m.Activo);
            }
            return query.OrderByDescending(m => m.EsPredeterminado).ThenBy(m => m.Nombre).ToListAsync(ct);
        }

        // Rastreado (tracked): el servicio lo modifica y luego guarda.
        public Task<MetodoPago?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.MetodosPago.FirstOrDefaultAsync(m => m.Id == id, ct);

        public Task<MetodoPago?> ObtenerPredeterminadoAsync(CancellationToken ct = default) =>
            _db.MetodosPago.AsNoTracking().FirstOrDefaultAsync(m => m.Activo && m.EsPredeterminado, ct);

        public Task<List<MetodoPago>> ObtenerTodosRastreadosAsync(CancellationToken ct = default) =>
            _db.MetodosPago.ToListAsync(ct);

        public async Task AgregarAsync(MetodoPago metodoPago, CancellationToken ct = default) =>
            await _db.MetodosPago.AddAsync(metodoPago, ct);

        public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
        {
            string normalizado = nombre.Trim().ToLower();
            return _db.MetodosPago.AnyAsync(
                m => m.Nombre.ToLower() == normalizado && (excluirId == null || m.Id != excluirId),
                ct);
        }
    }
}
