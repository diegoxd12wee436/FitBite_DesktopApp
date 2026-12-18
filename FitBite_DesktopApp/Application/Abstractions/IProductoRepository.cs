using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Acceso a datos de productos. La implementacion real vive en Infrastructure.
    public interface IProductoRepository
    {
        Task<List<Producto>> ObtenerActivosAsync(CancellationToken ct = default);
        Task<List<Producto>> ObtenerTodosAsync(CancellationToken ct = default);
        Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<List<Producto>> ObtenerStockBajoAsync(CancellationToken ct = default);
        Task AgregarAsync(Producto producto, CancellationToken ct = default);
    }
}
