using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class ProductoServiceTests
    {
        [Fact]
        public async Task AgregarProducto_GuardaYSePuedeLeer()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync("Pudines");
            var service = new ProductoService(db.UowFactory);

            var producto = await service.AgregarAsync(new Producto
            {
                Nombre = "  Pudin de chocolate  ",
                StockActual = 12m,
                StockMinimo = 3m,
                CategoriaId = categoria.Id
            }, costo: 8m, precio: 25m);

            Assert.True(producto.Id > 0);
            Assert.Equal("Pudin de chocolate", producto.Nombre);
            Assert.Equal(25m, producto.ObtenerPrecioBase()!.Precio);
            Assert.Equal(8m, producto.ObtenerPrecioBase()!.Costo);

            var activos = await service.ObtenerActivosAsync();
            Assert.Single(activos);
            Assert.Equal("Pudin de chocolate", activos[0].Nombre);
            Assert.Equal(2, activos[0].Localizaciones.Count);
        }

        [Fact]
        public async Task AgregarProducto_SinNombre_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var service = new ProductoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync(new Producto
            {
                Nombre = "   ",
                CategoriaId = categoria.Id
            }, costo: 0m, precio: 10m));
        }

        [Fact]
        public async Task AgregarProducto_ConCategoriaInexistente_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var service = new ProductoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync(new Producto
            {
                Nombre = "Pudin",
                CategoriaId = 999
            }, costo: 0m, precio: 10m));
        }

        [Fact]
        public async Task ModificarProducto_NoCambiaStockNiActivo()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var original = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 20m, stock: 5m);
            var service = new ProductoService(db.UowFactory);

            original.Nombre = "Pudin grande";
            original.StockActual = 999m;
            original.Activo = false;
            original.ImagenRuta = @"C:\fotos\pudin.jpg";
            await service.ModificarAsync(original, costo: 8m, precio: 28m);

            var guardado = await db.LeerProductoAsync(original.Id);
            Assert.NotNull(guardado);
            Assert.Equal("Pudin grande", guardado!.Nombre);
            Assert.Equal(28m, guardado.ObtenerPrecioBase()!.Precio);
            Assert.Equal(8m, guardado.ObtenerPrecioBase()!.Costo);
            Assert.Equal(5m, guardado.StockActual); // el stock no se toca desde aqui
            Assert.True(guardado.Activo);
            Assert.Equal(@"C:\fotos\pudin.jpg", guardado.ImagenRuta);
        }

        [Fact]
        public async Task DesactivarProducto_LoOcultaDeLosActivos()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var producto = await db.CrearProductoAsync(categoria.Id, "Pudin");
            var service = new ProductoService(db.UowFactory);

            await service.DesactivarAsync(producto.Id);

            Assert.Empty(await service.ObtenerActivosAsync());
            Assert.False((await db.LeerProductoAsync(producto.Id))!.Activo);
        }
    }
}
