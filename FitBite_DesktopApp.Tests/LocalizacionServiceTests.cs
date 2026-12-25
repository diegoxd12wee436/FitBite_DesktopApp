using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class LocalizacionServiceTests
    {
        [Fact]
        public async Task AgregarLocalizacion_CreaPreciosCopiandoLaBase()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var activo = await db.CrearProductoAsync(categoria.Id, "Arepa", precio: 100m, costo: 20m);
            var inactivo = await db.CrearProductoAsync(categoria.Id, "Viejo", precio: 40m, costo: 10m, activo: false);
            var service = new LocalizacionService(db.UowFactory);

            var nueva = await service.AgregarAsync("  Granada  ");

            Assert.True(nueva.Id > 2);
            Assert.Equal("Granada", nueva.Nombre);
            Assert.True(nueva.Activa);
            Assert.False(nueva.EsBase);

            var activoGuardado = await db.LeerProductoAsync(activo.Id);
            var precioActivo = activoGuardado!.ObtenerPrecioLocalizacion(nueva.Id);
            Assert.NotNull(precioActivo);
            Assert.Equal(100m, precioActivo!.Precio);
            Assert.Equal(20m, precioActivo.Costo);
            Assert.True(precioActivo.Disponible);

            var inactivoGuardado = await db.LeerProductoAsync(inactivo.Id);
            var precioInactivo = inactivoGuardado!.ObtenerPrecioLocalizacion(nueva.Id);
            Assert.NotNull(precioInactivo);
            Assert.False(precioInactivo!.Disponible);

            var activas = await service.ObtenerTodasAsync(soloActivas: true);
            Assert.Equal(3, activas.Count);
        }

        [Fact]
        public async Task Localizacion_NombreDuplicadoOVacio_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var service = new LocalizacionService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync("   "));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync("managua"));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.RenombrarAsync(2, "JINOTEPE"));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.RenombrarAsync(2, ""));
        }

        [Fact]
        public async Task RenombrarYDesactivarLocalizacion_RespetaLaPrincipal()
        {
            using var db = new TestDatabase();
            var service = new LocalizacionService(db.UowFactory);

            await service.RenombrarAsync(2, "Managua Centro");
            var todas = await service.ObtenerTodasAsync();
            Assert.Equal("Managua Centro", todas.Single(l => l.Id == 2).Nombre);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.DesactivarAsync(1));

            await service.DesactivarAsync(2);
            var activas = await service.ObtenerTodasAsync(soloActivas: true);
            Assert.Single(activas);
            Assert.Equal("Jinotepe", activas[0].Nombre);

            await service.ReactivarAsync(2);
            Assert.Equal(2, (await service.ObtenerTodasAsync(soloActivas: true)).Count);
        }

        [Fact]
        public async Task EstablecerBase_CambiaLaPrincipalYLosPreciosBase()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var producto = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 50m, costo: 20m, stock: 5m);
            var productos = new ProductoService(db.UowFactory);
            var actual = await db.LeerProductoAsync(producto.Id);
            await productos.ModificarAsync(actual!, costo: 30m, precio: 90m, disponible: true, localizacionId: 2);

            var service = new LocalizacionService(db.UowFactory);
            await service.EstablecerBaseAsync(2);

            var baseActual = await service.ObtenerBaseAsync();
            Assert.Equal(2, baseActual.Id);
            var todas = await service.ObtenerTodasAsync();
            Assert.Equal(2, todas.Single(l => l.EsBase).Id);

            var recargado = await db.LeerProductoAsync(producto.Id);
            Assert.Equal(90m, recargado!.ObtenerPrecioBase()!.Precio);
            Assert.Equal(50m, recargado.ObtenerPrecioLocalizacion(1)!.Precio);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.DesactivarAsync(2));
            await service.DesactivarAsync(1);
            Assert.Equal(2, (await service.ObtenerTodasAsync(soloActivas: true)).Single().Id);
        }

        [Fact]
        public void CalcularPrecioPropuesto_AplicaMargenAjusteYRedondeo()
        {
            // Margen sobre el costo: costo + 50 % = 30, redondeado al entero.
            Assert.Equal(30m, ProductoService.CalcularPrecioPropuesto(
                20m, 50m, ModoActualizacionPrecios.MargenSobreCosto, 50m, redondearAlEntero: true));

            // Redondeo a centavos cuando no se pide entero.
            Assert.Equal(130.78m, ProductoService.CalcularPrecioPropuesto(
                116.25m, 100m, ModoActualizacionPrecios.MargenSobreCosto, 12.5m, redondearAlEntero: false));

            // Un producto sin costo conserva su precio actual en modo margen.
            Assert.Equal(50m, ProductoService.CalcularPrecioPropuesto(
                0m, 50m, ModoActualizacionPrecios.MargenSobreCosto, 50m, redondearAlEntero: true));

            // Ajuste porcentual al alza y a la baja, con y sin redondeo al entero.
            Assert.Equal(27.5m, ProductoService.CalcularPrecioPropuesto(
                10m, 25m, ModoActualizacionPrecios.AjustePorcentual, 10m, redondearAlEntero: false));
            Assert.Equal(28m, ProductoService.CalcularPrecioPropuesto(
                10m, 25m, ModoActualizacionPrecios.AjustePorcentual, 10m, redondearAlEntero: true));
            Assert.Equal(90m, ProductoService.CalcularPrecioPropuesto(
                10m, 100m, ModoActualizacionPrecios.AjustePorcentual, -10m, redondearAlEntero: true));
        }

        [Fact]
        public async Task ActualizacionMasiva_SoloIncluyeDisponiblesYCambiaSoloEsaLocalizacion()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var arepa = await db.CrearProductoAsync(categoria.Id, "Arepa", precio: 50m, costo: 20m);
            var cafe = await db.CrearProductoAsync(categoria.Id, "Cafe", precio: 60m, costo: 30m);
            var viejo = await db.CrearProductoAsync(categoria.Id, "Viejo", precio: 40m, costo: 10m, activo: false);
            var productos = new ProductoService(db.UowFactory);

            // Cafe no se vende en Managua.
            var cafeActual = await db.LeerProductoAsync(cafe.Id);
            await productos.ModificarAsync(cafeActual!, costo: 30m, precio: 60m, disponible: false, localizacionId: 2);

            var propuesta = await productos.ObtenerPropuestaPreciosAsync(
                2, ModoActualizacionPrecios.MargenSobreCosto, 50m, redondearAlEntero: true);

            Assert.Single(propuesta);
            Assert.Equal(arepa.Id, propuesta[0].ProductoId);
            Assert.Equal(20m, propuesta[0].Costo);
            Assert.Equal(50m, propuesta[0].PrecioActual);
            Assert.Equal(30m, propuesta[0].PrecioNuevo);

            int actualizados = await productos.AplicarActualizacionPreciosAsync(
                2, new Dictionary<int, decimal> { [arepa.Id] = 77m });
            Assert.Equal(1, actualizados);

            var guardada = await db.LeerProductoAsync(arepa.Id);
            Assert.Equal(77m, guardada!.ObtenerPrecioLocalizacion(2)!.Precio);
            Assert.Equal(50m, guardada.ObtenerPrecioLocalizacion(1)!.Precio);
            Assert.Equal(60m, (await db.LeerProductoAsync(cafe.Id))!.ObtenerPrecioLocalizacion(2)!.Precio);
            Assert.Equal(40m, (await db.LeerProductoAsync(viejo.Id))!.ObtenerPrecioLocalizacion(2)!.Precio);

            // Si el precio nuevo es igual al actual no cuenta como cambio.
            Assert.Equal(0, await productos.AplicarActualizacionPreciosAsync(
                2, new Dictionary<int, decimal> { [arepa.Id] = 77m }));

            await Assert.ThrowsAsync<ReglaNegocioException>(() => productos.AplicarActualizacionPreciosAsync(
                2, new Dictionary<int, decimal> { [arepa.Id] = 0m }));

            // Una localizacion inactiva no se puede actualizar.
            await new LocalizacionService(db.UowFactory).DesactivarAsync(2);
            await Assert.ThrowsAsync<ReglaNegocioException>(() => productos.ObtenerPropuestaPreciosAsync(
                2, ModoActualizacionPrecios.AjustePorcentual, 10m));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => productos.AplicarActualizacionPreciosAsync(
                2, new Dictionary<int, decimal> { [arepa.Id] = 80m }));
        }
    }
}
