using FitBite_DesktopApp.Application.Abstractions;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    // Envuelve un DbContext y expone los repositorios que comparten esa misma conexion.
    public class UnitOfWork : IUnitOfWork
    {
        private readonly FitBiteDBContext _db;

        private IProductoRepository? _productos;
        private ICategoriaRepository? _categorias;
        private IVentaRepository? _ventas;
        private IFinanzaRepository? _finanzas;
        private IMovimientoInventarioRepository? _movimientos;
        private IMetodoPagoRepository? _metodosPago;
        private ICategoriaFinanzaRepository? _categoriasFinanza;
        private IConfiguracionNegocioRepository? _configuracionNegocio;

        public UnitOfWork(FitBiteDBContext db)
        {
            _db = db;
        }

        // Se crean "por pereza" (solo cuando se usan) para no instanciar repositorios de mas.
        public IProductoRepository Productos => _productos ??= new ProductoRepository(_db);
        public ICategoriaRepository Categorias => _categorias ??= new CategoriaRepository(_db);
        public IVentaRepository Ventas => _ventas ??= new VentaRepository(_db);
        public IFinanzaRepository Finanzas => _finanzas ??= new FinanzaRepository(_db);
        public IMovimientoInventarioRepository MovimientosInventario => _movimientos ??= new MovimientoInventarioRepository(_db);
        public IMetodoPagoRepository MetodosPago => _metodosPago ??= new MetodoPagoRepository(_db);
        public ICategoriaFinanzaRepository CategoriasFinanza => _categoriasFinanza ??= new CategoriaFinanzaRepository(_db);
        public IConfiguracionNegocioRepository ConfiguracionNegocio => _configuracionNegocio ??= new ConfiguracionNegocioRepository(_db);

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

        public void Dispose() => _db.Dispose();
    }
}
