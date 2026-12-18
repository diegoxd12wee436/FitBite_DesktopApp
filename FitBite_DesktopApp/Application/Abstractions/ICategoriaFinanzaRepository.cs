using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Categorias de finanzas editables, separadas por tipo (Gasto o Ingreso).
    public interface ICategoriaFinanzaRepository
    {
        Task<List<CategoriaFinanza>> ObtenerTodasAsync(bool soloActivas = true, TipoMovimiento? tipo = null, CancellationToken ct = default);
        Task<CategoriaFinanza?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<CategoriaFinanza?> ObtenerPorNombreAsync(string nombre, TipoMovimiento tipo, CancellationToken ct = default);
        Task AgregarAsync(CategoriaFinanza categoria, CancellationToken ct = default);
        Task<bool> ExisteNombreAsync(string nombre, TipoMovimiento tipo, int? excluirId = null, CancellationToken ct = default);
    }
}
