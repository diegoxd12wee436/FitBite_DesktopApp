using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    public class CategoriaRepository : ICategoriaRepository
    {
        private readonly FitBiteDBContext _db;

        public CategoriaRepository(FitBiteDBContext db)
        {
            _db = db;
        }

        public Task<List<Categoria>> ObtenerTodasAsync(bool soloActivas = true, CancellationToken ct = default)
        {
            var query = _db.Categorias.AsNoTracking().AsQueryable();
            if (soloActivas)
            {
                query = query.Where(c => c.Activo);
            }
            return query.OrderBy(c => c.NombreCategoria).ToListAsync(ct);
        }

        public Task<Categoria?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            _db.Categorias.FirstOrDefaultAsync(c => c.Id == id, ct);

        public async Task AgregarAsync(Categoria categoria, CancellationToken ct = default) =>
            await _db.Categorias.AddAsync(categoria, ct);

        public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
        {
            string normalizado = nombre.Trim().ToLower();
            return _db.Categorias.AnyAsync(
                c => c.NombreCategoria != null
                     && c.NombreCategoria.ToLower() == normalizado
                     && (excluirId == null || c.Id != excluirId),
                ct);
        }
    }
}
