using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class VentaLocalizacionTests
    {
        [Fact]
        public async Task Venta_EnManagua_UsaSuPrecioYComparteStock()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 50m, costo: 20m, stock: 10m);
            var productos = new ProductoService(db.UowFactory);
            var actual = await db.LeerProductoAsync(pudin.Id);
            await productos.ModificarAsync(actual!, costo: 20m, precio: 80m, disponible: true, localizacionId: 2);

            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var ventas = new VentaService(db.UowFactory);

            var ventaManagua = await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 2m } }, metodoId, 2);
            Assert.Equal(2, ventaManagua.LocalizacionId);
            Assert.Equal(160m, ventaManagua.Total);
            Assert.Equal(80m, ventaManagua.Detalles[0].PrecioUnitario);
            Assert.Equal(8m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);

            // En Jinotepe conserva su propio precio y descuenta del mismo stock.
            var ventaBase = await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId);
            Assert.Equal(1, ventaBase.LocalizacionId);
            Assert.Equal(50m, ventaBase.Total);
            Assert.Equal(7m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);

            // Anular la venta de Managua devuelve el stock compartido.
            await ventas.AnularVentaAsync(ventaManagua.Id);
            Assert.Equal(9m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Venta_ProductoNoDisponibleEnLaLocalizacion_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 50m, costo: 20m, stock: 5m);
            var productos = new ProductoService(db.UowFactory);
            var actual = await db.LeerProductoAsync(pudin.Id);
            await productos.ModificarAsync(actual!, costo: 20m, precio: 80m, disponible: false, localizacionId: 2);

            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var ventas = new VentaService(db.UowFactory);

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId, 2));

            Assert.Contains("no esta disponible en Managua", ex.Message);
            Assert.Equal(5m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
            Assert.Empty(await ventas.ObtenerPorFechaAsync(DateOnly.FromDateTime(DateTime.Now), incluirAnuladas: true));
        }

        [Fact]
        public async Task Venta_LocalizacionInactiva_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 50m, stock: 5m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var localizaciones = new LocalizacionService(db.UowFactory);
            await localizaciones.DesactivarAsync(2);

            var ventas = new VentaService(db.UowFactory);
            await Assert.ThrowsAsync<ReglaNegocioException>(() => ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId, 2));

            await localizaciones.ReactivarAsync(2);
            var venta = await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId, 2);
            Assert.Equal(2, venta.LocalizacionId);
        }

        [Fact]
        public async Task Finanzas_FiltranVentasPorLocalizacion()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 50m, costo: 20m, stock: 10m);
            var productos = new ProductoService(db.UowFactory);
            var actual = await db.LeerProductoAsync(pudin.Id);
            await productos.ModificarAsync(actual!, costo: 20m, precio: 80m, disponible: true, localizacionId: 2);

            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var ventas = new VentaService(db.UowFactory);
            await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId, 1);
            await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 2m } }, metodoId, 2);

            var finanzas = new FinanzaService(db.UowFactory);
            var hoy = DateOnly.FromDateTime(DateTime.Now);

            var todas = await finanzas.ObtenerResumenAsync(PeriodoResumen.Diario, hoy);
            Assert.Equal(210m, todas.TotalVentas);

            var soloManagua = await finanzas.ObtenerResumenAsync(PeriodoResumen.Diario, hoy, 2);
            Assert.Equal(160m, soloManagua.TotalVentas);

            var soloJinotepe = await finanzas.ObtenerResumenAsync(PeriodoResumen.Diario, hoy, 1);
            Assert.Equal(50m, soloJinotepe.TotalVentas);
        }
    }
}
