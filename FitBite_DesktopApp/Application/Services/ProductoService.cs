using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Reglas de negocio de productos. No conoce EF ni SQLite: solo habla con el UnitOfWork.
    // El costo y el precio viven por localizacion; el stock es compartido entre regiones.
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

        // Crea el producto con su costo y precio en la localizacion indicada (o la base).
        // En las demas localizaciones activas nace con los mismos valores y disponible para vender.
        public async Task<Producto> AgregarAsync(
            Producto producto,
            decimal costo,
            decimal precio,
            bool disponible = true,
            int? localizacionId = null,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(producto);
            ValidarDatos(producto, costo, precio, esNuevo: true);

            using var uow = _uowFactory.Create();
            await ValidarCategoriaAsync(uow, producto.CategoriaId, ct);

            var localizaciones = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: true, ct);
            if (localizaciones.Count == 0)
                throw new ReglaNegocioException("No hay localizaciones activas para asignar el precio del producto.");

            var localizacionElegida = ResolverLocalizacion(localizaciones, localizacionId, permiteInactivas: false);

            foreach (var localizacion in localizaciones)
            {
                bool esElegida = localizacion.Id == localizacionElegida.Id;
                producto.Localizaciones.Add(new ProductoLocalizacion
                {
                    LocalizacionId = localizacion.Id,
                    Costo = costo,
                    Precio = precio,
                    Disponible = esElegida ? disponible : true
                });
            }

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

        // Modifica los datos generales del producto y su costo/precio/disponibilidad
        // en la localizacion indicada (o en la base si no se indica).
        public async Task ModificarAsync(
            Producto producto,
            decimal costo,
            decimal precio,
            bool disponible = true,
            int? localizacionId = null,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(producto);
            ValidarDatos(producto, costo, precio, esNuevo: false);

            using var uow = _uowFactory.Create();
            var existente = await uow.Productos.ObtenerPorIdAsync(producto.Id, ct)
                ?? throw new NoEncontradoException("No se encontro el producto que quieres modificar.");

            await ValidarCategoriaAsync(uow, producto.CategoriaId, ct);

            var localizaciones = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: false, ct);
            var localizacionElegida = ResolverLocalizacion(localizaciones, localizacionId, permiteInactivas: false);

            existente.Nombre = producto.Nombre;
            existente.StockMinimo = producto.StockMinimo;
            existente.UnidadMedida = producto.UnidadMedida;
            existente.ImagenRuta = producto.ImagenRuta;
            existente.CategoriaId = producto.CategoriaId;
            // OJO: StockActual y Activo NO se cambian aqui.
            // El stock se mueve solo con entradas/salidas/ventas para dejar historial.

            var precioLocalizacion = existente.ObtenerPrecioLocalizacion(localizacionElegida.Id);
            if (precioLocalizacion == null)
            {
                precioLocalizacion = new ProductoLocalizacion
                {
                    ProductoId = existente.Id,
                    LocalizacionId = localizacionElegida.Id
                };
                existente.Localizaciones.Add(precioLocalizacion);
            }

            precioLocalizacion.Costo = costo;
            precioLocalizacion.Precio = precio;
            precioLocalizacion.Disponible = disponible;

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

            // Si se agrego una localizacion mientras estaba inactivo, le creamos su precio base.
            var localizaciones = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: true, ct);
            var baseProducto = producto.ObtenerPrecioBase();
            foreach (var localizacion in localizaciones)
            {
                if (producto.ObtenerPrecioLocalizacion(localizacion.Id) is not null)
                    continue;

                producto.Localizaciones.Add(new ProductoLocalizacion
                {
                    ProductoId = producto.Id,
                    LocalizacionId = localizacion.Id,
                    Costo = baseProducto?.Costo ?? 0m,
                    Precio = baseProducto?.Precio ?? 0m,
                    Disponible = true
                });
            }

            await uow.SaveChangesAsync(ct);
        }

        // ===== Actualizacion masiva de precios por localizacion =====

        // Calcula la propuesta para los productos activos que se venden en esa region, sin guardar.
        public async Task<List<PropuestaPrecioProducto>> ObtenerPropuestaPreciosAsync(
            int localizacionId,
            ModoActualizacionPrecios modo,
            decimal porcentaje,
            bool redondearAlEntero = false,
            CancellationToken ct = default)
        {
            ValidarParametrosActualizacion(modo, porcentaje);

            using var uow = _uowFactory.Create();
            var localizacion = await uow.Localizaciones.ObtenerPorIdAsync(localizacionId, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion para actualizar precios.");
            if (!localizacion.Activa)
                throw new ReglaNegocioException($"La localización «{localizacion.Nombre}» está inactiva.");

            var productos = await uow.Productos.ObtenerTodosAsync(ct);
            var propuesta = new List<PropuestaPrecioProducto>();

            foreach (var producto in productos
                         .Where(p => p.Activo)
                         .OrderBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                var precioLocalizacion = producto.ObtenerPrecioLocalizacion(localizacionId);
                if (precioLocalizacion == null || !precioLocalizacion.Disponible)
                    continue;

                decimal nuevo = CalcularPrecioPropuesto(
                    precioLocalizacion.Costo,
                    precioLocalizacion.Precio,
                    modo,
                    porcentaje,
                    redondearAlEntero);

                propuesta.Add(new PropuestaPrecioProducto
                {
                    ProductoId = producto.Id,
                    Nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "Sin nombre" : producto.Nombre.Trim(),
                    Costo = precioLocalizacion.Costo,
                    PrecioActual = precioLocalizacion.Precio,
                    PrecioNuevo = nuevo
                });
            }

            return propuesta;
        }

        // Aplica la propuesta (ya revisada o ajustada a mano) a la region indicada.
        // Devuelve cuantos productos cambiaron de precio.
        public async Task<int> AplicarActualizacionPreciosAsync(
            int localizacionId,
            IReadOnlyDictionary<int, decimal> preciosNuevos,
            CancellationToken ct = default)
        {
            if (preciosNuevos == null || preciosNuevos.Count == 0)
                throw new ReglaNegocioException("No hay precios nuevos para aplicar.");

            using var uow = _uowFactory.Create();
            var localizacion = await uow.Localizaciones.ObtenerPorIdAsync(localizacionId, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion para actualizar precios.");
            if (!localizacion.Activa)
                throw new ReglaNegocioException($"La localización «{localizacion.Nombre}» está inactiva.");

            int actualizados = 0;
            foreach (var (productoId, precioNuevo) in preciosNuevos)
            {
                if (precioNuevo <= 0)
                    throw new ReglaNegocioException("Todos los precios deben ser mayores a cero.");

                var producto = await uow.Productos.ObtenerPorIdAsync(productoId, ct)
                    ?? throw new NoEncontradoException("Uno de los productos ya no existe.");
                if (string.IsNullOrWhiteSpace(producto.Nombre))
                    throw new ReglaNegocioException("Uno de los productos no tiene nombre.");

                var precioLocalizacion = producto.ObtenerPrecioLocalizacion(localizacionId);
                if (precioLocalizacion == null)
                {
                    precioLocalizacion = new ProductoLocalizacion
                    {
                        ProductoId = producto.Id,
                        LocalizacionId = localizacionId
                    };
                    producto.Localizaciones.Add(precioLocalizacion);
                }

                if (precioLocalizacion.Precio != precioNuevo)
                {
                    precioLocalizacion.Precio = precioNuevo;
                    actualizados++;
                }
            }

            await uow.SaveChangesAsync(ct);
            return actualizados;
        }

        // Formula unica para la vista previa y para aplicar: se redondea a centavos y,
        // si se pide, al entero mas cercano (precios de venta en cordobas redondos).
        public static decimal CalcularPrecioPropuesto(
            decimal costo,
            decimal precioActual,
            ModoActualizacionPrecios modo,
            decimal porcentaje,
            bool redondearAlEntero)
        {
            decimal nuevo;
            if (modo == ModoActualizacionPrecios.MargenSobreCosto)
            {
                // Un producto sin costo registrado conserva su precio actual.
                nuevo = costo <= 0m ? precioActual : costo * (1m + porcentaje / 100m);
            }
            else
            {
                nuevo = precioActual * (1m + porcentaje / 100m);
            }

            nuevo = Math.Round(nuevo, 2, MidpointRounding.AwayFromZero);
            if (redondearAlEntero)
                nuevo = Math.Round(nuevo, 0, MidpointRounding.AwayFromZero);
            return nuevo;
        }

        private static void ValidarParametrosActualizacion(ModoActualizacionPrecios modo, decimal porcentaje)
        {
            if (!Enum.IsDefined(modo))
                throw new ReglaNegocioException("Selecciona cómo quieres calcular los precios nuevos.");
            if (modo == ModoActualizacionPrecios.MargenSobreCosto && porcentaje < 0m)
                throw new ReglaNegocioException("El porcentaje de margen no puede ser negativo.");
            if (modo == ModoActualizacionPrecios.AjustePorcentual && porcentaje <= -100m)
                throw new ReglaNegocioException("El ajuste porcentual debe ser mayor a -100 %.");
        }

        private static void ValidarDatos(Producto producto, decimal costo, decimal precio, bool esNuevo)
        {
            ArgumentNullException.ThrowIfNull(producto);

            if (string.IsNullOrWhiteSpace(producto.Nombre))
                throw new ReglaNegocioException("El nombre del producto es obligatorio.");

            if (precio <= 0)
                throw new ReglaNegocioException("El precio de venta debe ser mayor a cero.");

            if (costo < 0)
                throw new ReglaNegocioException("El costo unitario no puede ser negativo.");

            if (producto.StockMinimo < 0)
                throw new ReglaNegocioException("El stock minimo no puede ser negativo.");

            if (esNuevo && producto.StockActual < 0)
                throw new ReglaNegocioException("El stock inicial no puede ser negativo.");

            producto.Nombre = producto.Nombre.Trim();
        }

        private static Localizacion ResolverLocalizacion(
            List<Localizacion> localizaciones,
            int? localizacionId,
            bool permiteInactivas)
        {
            if (localizacionId.HasValue)
            {
                var elegida = localizaciones.FirstOrDefault(l => l.Id == localizacionId.Value)
                    ?? throw new NoEncontradoException("No se encontro la localizacion seleccionada.");
                if (!permiteInactivas && !elegida.Activa)
                    throw new ReglaNegocioException($"La localización «{elegida.Nombre}» está inactiva.");
                return elegida;
            }

            var baseActual = localizaciones.FirstOrDefault(l => l.EsBase && (permiteInactivas || l.Activa))
                ?? localizaciones.FirstOrDefault(l => permiteInactivas || l.Activa);
            if (baseActual == null)
                throw new ReglaNegocioException("No hay una localizacion activa para asignar el precio.");
            return baseActual;
        }

        private static async Task ValidarCategoriaAsync(IUnitOfWork uow, int categoriaId, CancellationToken ct)
        {
            var categoria = await uow.Categorias.ObtenerPorIdAsync(categoriaId, ct);
            if (categoria == null)
                throw new ReglaNegocioException("Selecciona una categoria valida para el producto.");
        }
    }
}
