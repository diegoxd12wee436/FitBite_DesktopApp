using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Abstractions
{
    // Metodos de pago editables (Efectivo, Tarjeta, Transferencia...).
    public interface IMetodoPagoRepository
    {
        Task<List<MetodoPago>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default);
        Task<MetodoPago?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<MetodoPago?> ObtenerPredeterminadoAsync(CancellationToken ct = default);
        Task<List<MetodoPago>> ObtenerTodosRastreadosAsync(CancellationToken ct = default);
        Task AgregarAsync(MetodoPago metodoPago, CancellationToken ct = default);
        Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);
    }
}
