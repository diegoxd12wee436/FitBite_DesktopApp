using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class VentaServiceTests
    {
        [Fact]
        public async Task Venta_DescuentaStockYGuardaDetalles()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 10m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            var venta = await service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 3m } },
                metodoId);

            Assert.True(venta.Id > 0);
            Assert.Equal(75m, venta.Total);
            Assert.Equal(1, venta.MetodoPagoId); // Efectivo (semilla)
            Assert.Single(venta.Detalles);
            Assert.Equal(3m, venta.Detalles[0].Cantidad);
            Assert.Equal(25m, venta.Detalles[0].PrecioUnitario);

            // El stock se lee de la base, no del objeto venta
            var productoGuardado = await db.LeerProductoAsync(pudin.Id);
            Assert.Equal(7m, productoGuardado!.StockActual);
        }

        [Fact]
        public async Task Venta_ProductoRepetidoEnCarrito_SumaCantidades()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 10m, stock: 10m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            var venta = await service.VentaARealizarAsync(new List<Carrito>
            {
                new() { IdProducto = pudin.Id, Cantidad = 2m },
                new() { IdProducto = pudin.Id, Cantidad = 3m }
            }, metodoId);

            Assert.Equal(50m, venta.Total);
            Assert.Single(venta.Detalles);
            Assert.Equal(5m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Venta_SinStock_LanzaStockInsuficienteYNoCambiaNada()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 2m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            await Assert.ThrowsAsync<StockInsuficienteException>(() => service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 3m } },
                metodoId));

            Assert.Equal(2m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
            Assert.Empty(await service.ObtenerPorFechaAsync(DateOnly.FromDateTime(DateTime.Now), incluirAnuladas: true));
        }

        [Fact]
        public async Task Venta_ProductoInactivo_AvisaInactivoAntesQueStock()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 0m, activo: false);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } },
                metodoId));

            Assert.Contains("inactivo", ex.Message);
        }

        [Fact]
        public async Task Venta_CarritoVacio_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.VentaARealizarAsync(new List<Carrito>(), metodoId));
        }

        [Fact]
        public async Task Venta_CantidadCero_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 5m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 0m } },
                metodoId));
        }

        [Fact]
        public async Task Venta_MetodoPagoInactivo_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 5m);
            var service = new VentaService(db.UowFactory);

            // El metodo 3 (Transferencia) existe pero lo desactivamos desde el servicio.
            var metodosService = new MetodoPagoService(db.UowFactory);
            await metodosService.DesactivarAsync(3);
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } },
                3));
        }

        [Fact]
        public async Task AnularVenta_DevuelveStockYMarcaAnulada()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 10m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            var venta = await service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 4m } },
                metodoId);

            await service.AnularVentaAsync(venta.Id);

            Assert.Equal(10m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);

            using var uow = db.UowFactory.Create();
            var ventaGuardada = await uow.Ventas.ObtenerPorIdConDetallesAsync(venta.Id);
            Assert.True(ventaGuardada!.Anulada);
            Assert.Empty(await service.ObtenerPorFechaAsync(DateOnly.FromDateTime(DateTime.Now)));
            Assert.Single(await service.ObtenerPorFechaAsync(DateOnly.FromDateTime(DateTime.Now), incluirAnuladas: true));
        }

        [Fact]
        public async Task AnularVenta_DosVeces_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 10m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var service = new VentaService(db.UowFactory);

            var venta = await service.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } },
                metodoId);

            await service.AnularVentaAsync(venta.Id);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AnularVentaAsync(venta.Id));
            Assert.Equal(10m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }
    }
}
