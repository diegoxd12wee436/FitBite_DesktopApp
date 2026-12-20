using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Reglas de negocio de productos. No conoce EF ni SQLite: solo habla con el UnitOfWork.
    public class ProductoService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public ProductoService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<Producto>> ObtenerActivosAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Productos.ObtenerActivosAsync(ct);
        }

        public async Task<List<Producto>> ObtenerTodosAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Productos.ObtenerTodosAsync(ct);
        }

        public async Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Productos.ObtenerPorIdAsync(id, ct);
        }

        public async Task<List<Producto>> ObtenerStockBajoAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Productos.ObtenerStockBajoAsync(ct);
        }

        public async Task<Producto> AgregarAsync(Producto producto, CancellationToken ct = default)
        {
            ValidarDatos(producto, esNuevo: true);

            using var uow = _uowFactory.Create();
            await ValidarCategoriaAsync(uow, producto.CategoriaId, ct);

            await uow.Productos.AgregarAsync(producto, ct);

            // Si nace con stock, dejamos el movimiento de entrada para que el historial cuadre.
            if (producto.StockActual > 0)
            {
                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    Tipo = TipoMovimientoInventario.Entrada,
                    Cantidad = producto.StockActual,
                    Motivo = "Stock inicial",
                    Producto = producto
                }, ct);
            }

            await uow.SaveChangesAsync(ct);
            return producto;
        }

        public async Task ModificarAsync(Producto producto, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(producto);
            ValidarDatos(producto, esNuevo: false);

            using var uow = _uowFactory.Create();
            var existente = await uow.Productos.ObtenerPorIdAsync(producto.Id, ct)
                ?? throw new NoEncontradoException("No se encontro el producto que quieres modificar.");

            await ValidarCategoriaAsync(uow, producto.CategoriaId, ct);

            existente.Nombre = producto.Nombre;
            existente.CostoUnitario = producto.CostoUnitario;
            existente.PrecioVenta = producto.PrecioVenta;
            existente.StockMinimo = producto.StockMinimo;
            existente.UnidadMedida = producto.UnidadMedida;
            existente.ImagenRuta = producto.ImagenRuta;
            existente.CategoriaId = producto.CategoriaId;
            // OJO: StockActual y Activo NO se cambian aqui.
            // El stock se mueve solo con entradas/salidas/ventas para dejar historial.

            await uow.SaveChangesAsync(ct);
        }

        // Baja logica: el producto no se borra, solo deja de aparecer para vender.
        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var producto = await uow.Productos.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el producto que quieres desactivar.");

            producto.Activo = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var producto = await uow.Productos.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el producto que quieres reactivar.");

            producto.Activo = true;
            await uow.SaveChangesAsync(ct);
        }

        private static void ValidarDatos(Producto producto, bool esNuevo)
        {
            ArgumentNullException.ThrowIfNull(producto);

            if (string.IsNullOrWhiteSpace(producto.Nombre))
                throw new ReglaNegocioException("El nombre del producto es obligatorio.");

            if (producto.PrecioVenta <= 0)
                throw new ReglaNegocioException("El precio de venta debe ser mayor a cero.");

            if (producto.CostoUnitario < 0)
                throw new ReglaNegocioException("El costo unitario no puede ser negativo.");

            if (producto.StockMinimo < 0)
                throw new ReglaNegocioException("El stock minimo no puede ser negativo.");

            if (esNuevo && producto.StockActual < 0)
                throw new ReglaNegocioException("El stock inicial no puede ser negativo.");

            producto.Nombre = producto.Nombre.Trim();
        }

        private static async Task ValidarCategoriaAsync(IUnitOfWork uow, int categoriaId, CancellationToken ct)
        {
            var categoria = await uow.Categorias.ObtenerPorIdAsync(categoriaId, ct);
            if (categoria == null)
                throw new ReglaNegocioException("Selecciona una categoria valida para el producto.");
        }
    }
}
