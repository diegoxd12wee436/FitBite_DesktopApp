namespace FitBite_DesktopApp.Application.Abstractions
{
    // Agrupa los repositorios de UNA operacion. SaveChangesAsync guarda todo junto
    // en una sola transaccion (ej: venta + detalles + stock + movimiento de inventario).
    public interface IUnitOfWork : IDisposable
    {
        IProductoRepository Productos { get; }
        ILocalizacionRepository Localizaciones { get; }
        ICategoriaRepository Categorias { get; }
        IVentaRepository Ventas { get; }
        IFinanzaRepository Finanzas { get; }
        IMovimientoInventarioRepository MovimientosInventario { get; }
        IMetodoPagoRepository MetodosPago { get; }
        ICategoriaFinanzaRepository CategoriasFinanza { get; }
        IConfiguracionNegocioRepository ConfiguracionNegocio { get; }
        IEmpleadoRepository Empleados { get; }
        IAsistenciaEmpleadoRepository Asistencias { get; }
        IPagoEmpleadoRepository PagosEmpleados { get; }
        IEncargoRepository Encargos { get; }

        Task<int> SaveChangesAsync(CancellationToken ct = default);
    }
}
