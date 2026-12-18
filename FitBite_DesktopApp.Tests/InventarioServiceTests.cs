using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class InventarioServiceTests
    {
        [Fact]
        public async Task Entrada_SumaStockYRegistraMovimiento()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 4m);
            var service = new InventarioService(db.UowFactory);

            var movimiento = await service.RegistrarEntradaAsync(pudin.Id, 6m, "  Compra a proveedor  ");

            Assert.Equal(TipoMovimientoInventario.Entrada, movimiento.Tipo);
            Assert.Equal(6m, movimiento.Cantidad);
            Assert.Equal("Compra a proveedor", movimiento.Motivo);
            Assert.Equal(10m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Salida_RestaStockYUsaMotivoPorDefecto()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 10m);
            var service = new InventarioService(db.UowFactory);

            var movimiento = await service.RegistrarSalidaAsync(pudin.Id, 3m, "   ");

            Assert.Equal(TipoMovimientoInventario.Salida, movimiento.Tipo);
            Assert.Equal(3m, movimiento.Cantidad);
            Assert.Equal("Salida de inventario", movimiento.Motivo);
            Assert.Equal(7m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Salida_SinStockSuficiente_NoCambiaStock()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 2m);
            var service = new InventarioService(db.UowFactory);

            await Assert.ThrowsAsync<StockInsuficienteException>(() =>
                service.RegistrarSalidaAsync(pudin.Id, 3m, "Merma"));

            Assert.Equal(2m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
            Assert.Empty(await service.ObtenerHistorialAsync());
        }

        [Fact]
        public async Task CantidadCeroONegativa_LanzaRegla()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 2m);
            var service = new InventarioService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.RegistrarEntradaAsync(pudin.Id, 0m));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.RegistrarSalidaAsync(pudin.Id, -1m));
        }

        [Fact]
        public async Task Ajuste_MayorRegistraEntradaYMenorRegistraSalida()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 5m);
            var service = new InventarioService(db.UowFactory);

            var sube = await service.AjustarStockAsync(pudin.Id, 8m, "Conteo fisico");
            Assert.Equal(TipoMovimientoInventario.Entrada, sube.Tipo);
            Assert.Equal(3m, sube.Cantidad);
            Assert.Equal(8m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);

            var baja = await service.AjustarStockAsync(pudin.Id, 2m, "Conteo fisico");
            Assert.Equal(TipoMovimientoInventario.Salida, baja.Tipo);
            Assert.Equal(6m, baja.Cantidad);
            Assert.Equal(2m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Ajuste_MismoStockONegativo_LanzaRegla()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 5m);
            var service = new InventarioService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AjustarStockAsync(pudin.Id, 5m));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AjustarStockAsync(pudin.Id, -1m));
        }

        [Fact]
        public async Task ProductoInexistente_LanzaNoEncontrado()
        {
            using var db = new TestDatabase();
            var service = new InventarioService(db.UowFactory);

            await Assert.ThrowsAsync<NoEncontradoException>(() => service.RegistrarEntradaAsync(999, 1m));
        }

        [Fact]
        public async Task Historial_FiltraPorProductoTipoYFecha()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", stock: 0m);
            var flan = await db.CrearProductoAsync(categoria.Id, "Flan", stock: 0m);

            using (var uow = db.UowFactory.Create())
            {
                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    ProductoId = pudin.Id, Tipo = TipoMovimientoInventario.Entrada, Cantidad = 10m,
                    Fecha = new DateOnly(2026, 12, 1), Motivo = "Compra"
                });
                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    ProductoId = pudin.Id, Tipo = TipoMovimientoInventario.Salida, Cantidad = 2m,
                    Fecha = new DateOnly(2026, 12, 10), Motivo = "Merma"
                });
                await uow.MovimientosInventario.AgregarAsync(new MovimientoInventario
                {
                    ProductoId = flan.Id, Tipo = TipoMovimientoInventario.Entrada, Cantidad = 5m,
                    Fecha = new DateOnly(2026, 12, 10), Motivo = "Compra"
                });
                await uow.SaveChangesAsync();
            }

            var service = new InventarioService(db.UowFactory);

            var todos = await service.ObtenerHistorialAsync();
            Assert.Equal(3, todos.Count);
            Assert.All(todos, m => Assert.NotNull(m.Producto));

            var delPudin = await service.ObtenerHistorialAsync(productoId: pudin.Id);
            Assert.Equal(2, delPudin.Count);
            Assert.Equal(new DateOnly(2026, 12, 10), delPudin[0].Fecha); // mas reciente primero

            var entradas = await service.ObtenerHistorialAsync(tipo: TipoMovimientoInventario.Entrada);
            Assert.Equal(2, entradas.Count);

            var rango = await service.ObtenerHistorialAsync(
                desde: new DateOnly(2026, 12, 2), hasta: new DateOnly(2026, 12, 31));
            Assert.Equal(2, rango.Count);
            Assert.All(rango, m => Assert.Equal(new DateOnly(2026, 12, 10), m.Fecha));

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.ObtenerHistorialAsync(
                desde: new DateOnly(2026, 12, 31), hasta: new DateOnly(2026, 12, 1)));
        }

        [Fact]
        public async Task VentaYAnulacion_DejanMovimientosEnElHistorial()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var productos = new ProductoService(db.UowFactory);
            var pudin = await productos.AgregarAsync(new Producto
            {
                Nombre = "Pudin",
                PrecioVenta = 25m,
                StockActual = 10m,
                CategoriaId = categoria.Id
            });

            var ventas = new VentaService(db.UowFactory);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var venta = await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 3m } }, metodoId);
            await ventas.AnularVentaAsync(venta.Id);

            var inventario = new InventarioService(db.UowFactory);
            var historial = await inventario.ObtenerHistorialAsync(productoId: pudin.Id);

            Assert.Equal(3, historial.Count);
            Assert.Equal("Stock inicial", historial[2].Motivo);
            Assert.Equal(TipoMovimientoInventario.Salida, historial[1].Tipo);
            Assert.Equal(3m, historial[1].Cantidad);
            Assert.Equal(TipoMovimientoInventario.Entrada, historial[0].Tipo);
            Assert.Contains($"#{venta.Id}", historial[0].Motivo);
            Assert.Equal(10m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }
    }
}
