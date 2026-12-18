using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class CategoriaFinanzaRepository : ICategoriaFinanzaRepository
    {
        private readonly FitBiteDBContext _db;

        public CategoriaFinanzaRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public Task<List<CategoriaFinanza>> ObtenerTodasAsync(bool soloActivas = true, TipoMovimiento? tipo = null, CancellationToken ct = default)
        {
            var query = _db.CategoriasFinanza.AsNoTracking().AsQueryable();
            if (soloActivas)
            {
                query = query.Where(c => c.Activo);
            }
            if (tipo != null)
            {
                query = query.Where(c => c.Tipo == tipo);
            }
            return query.OrderBy(c => c.Tipo).ThenBy(c => c.Nombre).ToListAsync(ct);
        }

        public Task<CategoriaFinanza?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.CategoriasFinanza.FirstOrDefaultAsync(c => c.Id == id, ct);

        public Task<CategoriaFinanza?> ObtenerPorNombreAsync(string nombre, TipoMovimiento tipo, CancellationToken ct = default)
        {
            string normalizado = nombre.Trim().ToLower();
            return _db.CategoriasFinanza.FirstOrDefaultAsync(
                c => c.Nombre.ToLower() == normalizado && c.Tipo == tipo, ct);
        }

        public async Task AgregarAsync(CategoriaFinanza categoria, CancellationToken ct = default) =>
            await _db.CategoriasFinanza.AddAsync(categoria, ct);

        public Task<bool> ExisteNombreAsync(string nombre, TipoMovimiento tipo, int? excluirId = null, CancellationToken ct = default)
        {
            string normalizado = nombre.Trim().ToLower();
            return _db.CategoriasFinanza.AnyAsync(
                c => c.Nombre.ToLower() == normalizado
                     && c.Tipo == tipo
                     && (excluirId == null || c.Id != excluirId),
                ct);
        }
    }
}
