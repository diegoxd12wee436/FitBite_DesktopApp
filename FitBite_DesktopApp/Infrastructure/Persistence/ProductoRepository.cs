using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class ProductoRepository : IProductoRepository
    {
        private readonly FitBiteDBContext _db;

        public ProductoRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        // AsNoTracking: lecturas rapidas que no se quedan pegadas al contexto.
        public Task<List<Producto>> ObtenerActivosAsync(CancellationToken ct = default) =>
            _db.Productos.AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Localizaciones)
                    .ThenInclude(l => l.Localizacion)
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync(ct);

        public Task<List<Producto>> ObtenerTodosAsync(CancellationToken ct = default) =>
            _db.Productos.AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Localizaciones)
                    .ThenInclude(l => l.Localizacion)
                .OrderBy(p => p.Nombre)
                .ToListAsync(ct);

        // Este si se rastrea (sin AsNoTracking) porque el servicio lo va a modificar.
        // Incluye los precios por localizacion para editarlos en la misma operacion.
        public Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.Productos
                .Include(p => p.Localizaciones)
                    .ThenInclude(l => l.Localizacion)
                .FirstOrDefaultAsync(p => p.Id == id, ct);

        public Task<List<Producto>> ObtenerStockBajoAsync(CancellationToken ct = default) =>
            _db.Productos.AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Localizaciones)
                    .ThenInclude(l => l.Localizacion)
                .Where(p => p.Activo && p.StockActual <= p.StockMinimo)
                .OrderBy(p => p.Nombre)
                .ToListAsync(ct);

        public async Task AgregarAsync(Producto producto, CancellationToken ct = default) =>
            await _db.Productos.AddAsync(producto, ct);
    }
}
