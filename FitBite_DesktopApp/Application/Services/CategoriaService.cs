using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Categorias de productos (ej: Pudines, Bebidas, Ropa...). Editables por el negocio.
    public class CategoriaService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public CategoriaService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<Categoria>> ObtenerTodasAsync(bool soloActivas = true, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Categorias.ObtenerTodasAsync(soloActivas, ct);
        }

        public async Task<Categoria> AgregarAsync(string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            if (await uow.Categorias.ExisteNombreAsync(limpio, null, ct))
                throw new ReglaNegocioException($"Ya existe una categoria llamada '{limpio}'.");

            var categoria = new Categoria { Nombre = limpio, Activo = true };
            await uow.Categorias.AgregarAsync(categoria, ct);
            await uow.SaveChangesAsync(ct);
            return categoria;
        }

        public async Task RenombrarAsync(int id, string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var categoria = await uow.Categorias.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la categoria.");

            if (await uow.Categorias.ExisteNombreAsync(limpio, id, ct))
                throw new ReglaNegocioException($"Ya existe una categoria llamada '{limpio}'.");

            categoria.Nombre = limpio;
            await uow.SaveChangesAsync(ct);
        }

        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var categoria = await uow.Categorias.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la categoria.");

            categoria.Activo = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var categoria = await uow.Categorias.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la categoria.");

            categoria.Activo = true;
            await uow.SaveChangesAsync(ct);
        }

        private static string NormalizarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ReglaNegocioException("El nombre de la categoria es obligatorio.");
            return nombre.Trim();
        }
    }
}
