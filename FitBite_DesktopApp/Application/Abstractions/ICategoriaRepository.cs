using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Categorias de productos (editables por el negocio).
    public interface ICategoriaRepository
    {
        Task<List<Categoria>> ObtenerTodasAsync(bool soloActivas = true, CancellationToken ct = default);
        Task<Categoria?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task AgregarAsync(Categoria categoria, CancellationToken ct = default);
        Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);
    }
}
