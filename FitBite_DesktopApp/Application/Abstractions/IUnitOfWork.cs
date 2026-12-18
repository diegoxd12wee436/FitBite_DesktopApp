namespace FitBite_DesktopApp.Application.Abstractions
{
    // Agrupa los repositorios de UNA operacion. SaveChangesAsync guarda todo junto
    // en una sola transaccion (ej: venta + detalles + stock + movimiento de inventario).
    public interface IUnitOfWork : IDisposable
    {
        IProductoRepository Productos { get; }
        ICategoriaRepository Categorias { get; }
        IVentaRepository Ventas { get; }
        IFinanzaRepository Finanzas { get; }
        IMovimientoInventarioRepository MovimientosInventario { get; }

        Task<int> SaveChangesAsync(CancellationToken ct = default);
    }
}
