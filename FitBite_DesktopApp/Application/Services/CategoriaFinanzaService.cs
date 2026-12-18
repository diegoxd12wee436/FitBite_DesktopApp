using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Categorias de finanzas editables (separadas en Gastos e Ingresos).
    public class CategoriaFinanzaService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public CategoriaFinanzaService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<CategoriaFinanza>> ObtenerTodasAsync(bool soloActivas = true, TipoMovimiento? tipo = null, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.CategoriasFinanza.ObtenerTodasAsync(soloActivas, tipo, ct);
        }

        public async Task<CategoriaFinanza> AgregarAsync(string nombre, TipoMovimiento tipo, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);
            if (!Enum.IsDefined(tipo))
                throw new ReglaNegocioException("El tipo de categoria debe ser Gasto o Ingreso.");

            using var uow = _uowFactory.Create();
            if (await uow.CategoriasFinanza.ExisteNombreAsync(limpio, tipo, null, ct))
                throw new ReglaNegocioException($"Ya existe una categoria de {(tipo == TipoMovimiento.Gasto ? "gasto" : "ingreso")} llamada '{limpio}'.");

            var categoria = new CategoriaFinanza { Nombre = limpio, Tipo = tipo, Activo = true };
            await uow.CategoriasFinanza.AgregarAsync(categoria, ct);
            await uow.SaveChangesAsync(ct);
            return categoria;
        }

        public async Task RenombrarAsync(int id, string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var categoria = await uow.CategoriasFinanza.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la categoria.");

            if (await uow.CategoriasFinanza.ExisteNombreAsync(limpio, categoria.Tipo, id, ct))
                throw new ReglaNegocioException($"Ya existe una categoria de ese tipo llamada '{limpio}'.");

            categoria.Nombre = limpio;
            await uow.SaveChangesAsync(ct);
        }

        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var categoria = await uow.CategoriasFinanza.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la categoria.");

            categoria.Activo = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var categoria = await uow.CategoriasFinanza.ObtenerPorIdAsync(id, ct)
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
