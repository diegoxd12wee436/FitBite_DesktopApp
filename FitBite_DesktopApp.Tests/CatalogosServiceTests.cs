using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class CatalogosServiceTests
    {
        [Fact]
        public async Task Categoria_AgregarYDuplicado()
        {
            using var db = new TestDatabase();
            var service = new CategoriaService(db.UowFactory);

            var categoria = await service.AgregarAsync("  Bebidas  ");
            Assert.Equal("Bebidas", categoria.Nombre);
            // La migracion deja la categoria generica "General" por defecto.
            Assert.Contains(await service.ObtenerTodasAsync(), c => c.Nombre == "Bebidas");

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync("bebidas"));
            Assert.Contains("Ya existe", ex.Message);
        }

        [Fact]
        public async Task Categoria_RenombrarYDesactivar()
        {
            using var db = new TestDatabase();
            var service = new CategoriaService(db.UowFactory);
            var categoria = await service.AgregarAsync("Bebidas");

            await service.RenombrarAsync(categoria.Id, "Bebidas frias");
            await service.DesactivarAsync(categoria.Id);

            Assert.DoesNotContain(await service.ObtenerTodasAsync(), c => c.Id == categoria.Id);
            var todas = await service.ObtenerTodasAsync(soloActivas: false);
            Assert.Equal("Bebidas frias", todas.Single(c => c.Id == categoria.Id).Nombre);
        }

        [Fact]
        public async Task MetodoPago_SemillaConEfectivoPredeterminado()
        {
            using var db = new TestDatabase();
            var service = new MetodoPagoService(db.UowFactory);

            var todos = await service.ObtenerTodosAsync();
            Assert.Equal(3, todos.Count);
            Assert.Equal("Efectivo", todos[0].Nombre);
            Assert.True(todos[0].EsPredeterminado);
            Assert.Equal("Efectivo", (await service.ObtenerPredeterminadoAsync()).Nombre);
        }

        [Fact]
        public async Task MetodoPago_AgregarPredeterminadoQuitaElAnterior()
        {
            using var db = new TestDatabase();
            var service = new MetodoPagoService(db.UowFactory);

            var nuevo = await service.AgregarAsync("Transferencia directa", esPredeterminado: true);
            Assert.True(nuevo.EsPredeterminado);

            var predeterminado = await service.ObtenerPredeterminadoAsync();
            Assert.Equal("Transferencia directa", predeterminado.Nombre);

            var todos = await service.ObtenerTodosAsync();
            Assert.Single(todos, m => m.EsPredeterminado);
        }

        [Fact]
        public async Task MetodoPago_AgregarDuplicado_LanzaRegla()
        {
            using var db = new TestDatabase();
            var service = new MetodoPagoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync("efectivo"));
        }

        [Fact]
        public async Task MetodoPago_NoPermiteDesactivarPredeterminado()
        {
            using var db = new TestDatabase();
            var service = new MetodoPagoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.DesactivarAsync(1));
            Assert.True((await service.ObtenerPredeterminadoAsync()).Activo);
        }

        [Fact]
        public async Task MetodoPago_CambiarPredeterminadoYPermiteDesactivarElAnterior()
        {
            using var db = new TestDatabase();
            var service = new MetodoPagoService(db.UowFactory);

            await service.EstablecerPredeterminadoAsync(2);
            await service.DesactivarAsync(1);

            var predeterminado = await service.ObtenerPredeterminadoAsync();
            Assert.Equal(2, predeterminado.Id);
            Assert.Equal(2, (await service.ObtenerTodosAsync()).Count);
            Assert.Equal(3, (await service.ObtenerTodosAsync(soloActivos: false)).Count);
        }

        [Fact]
        public async Task CategoriaFinanza_MismoNombrePermitidoEnOtroTipo()
        {
            using var db = new TestDatabase();
            var service = new CategoriaFinanzaService(db.UowFactory);

            var gasto = await service.AgregarAsync("Ventas", TipoMovimiento.Gasto);
            var ingreso = await service.AgregarAsync("Ventas", TipoMovimiento.Ingreso);
            Assert.NotEqual(gasto.Id, ingreso.Id);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync("ventas", TipoMovimiento.Gasto));

            var gastos = await service.ObtenerTodasAsync(tipo: TipoMovimiento.Gasto);
            Assert.Contains(gastos, c => c.Nombre == "Insumos");
            Assert.Contains(gastos, c => c.Nombre == "Ventas");
        }

        [Fact]
        public async Task ConfiguracionNegocio_DevuelveValoresPorDefectoYGuardaCambios()
        {
            using var db = new TestDatabase();
            var service = new ConfiguracionNegocioService(db.UowFactory);

            var config = await service.ObtenerAsync();
            Assert.Equal("Mi negocio", config.NombreNegocio);
            Assert.Equal("$", config.Moneda);
            Assert.Equal(1, config.Id);

            config.NombreNegocio = "  FitBite  ";
            config.Moneda = " MXN ";
            config.RutaRespaldo = @"C:\Respaldos";
            await service.GuardarAsync(config);

            var guardada = await service.ObtenerAsync();
            Assert.Equal("FitBite", guardada.NombreNegocio);
            Assert.Equal("MXN", guardada.Moneda);
            Assert.Equal(@"C:\Respaldos", guardada.RutaRespaldo);
        }

        [Fact]
        public async Task ConfiguracionNegocio_SinNombre_LanzaRegla()
        {
            using var db = new TestDatabase();
            var service = new ConfiguracionNegocioService(db.UowFactory);

            var config = await service.ObtenerAsync();
            config.NombreNegocio = "   ";

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.GuardarAsync(config));
        }
    }
}
