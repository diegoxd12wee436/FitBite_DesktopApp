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
                PrecioVenta = 25m,
                CostoUnitario = 8m,
                StockActual = 12m,
                StockMinimo = 3m,
                CategoriaId = categoria.Id
            });

            Assert.True(producto.Id > 0);
            Assert.Equal("Pudin de chocolate", producto.Nombre);

            var activos = await service.ObtenerActivosAsync();
            Assert.Single(activos);
            Assert.Equal("Pudin de chocolate", activos[0].Nombre);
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
                PrecioVenta = 10m,
                CategoriaId = categoria.Id
            }));
        }

        [Fact]
        public async Task AgregarProducto_ConCategoriaInexistente_LanzaReglaDeNegocio()
        {
            using var db = new TestDatabase();
            var service = new ProductoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarAsync(new Producto
            {
                Nombre = "Pudin",
                PrecioVenta = 10m,
                CategoriaId = 999
            }));
        }

        [Fact]
        public async Task ModificarProducto_NoCambiaStockNiActivo()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var original = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 20m, stock: 5m);
            var service = new ProductoService(db.UowFactory);

            original.Nombre = "Pudin grande";
            original.PrecioVenta = 28m;
            original.StockActual = 999m;
            original.Activo = false;
            original.ImagenRuta = @"C:\fotos\pudin.jpg";
            await service.ModificarAsync(original);

            var guardado = await db.LeerProductoAsync(original.Id);
            Assert.NotNull(guardado);
            Assert.Equal("Pudin grande", guardado!.Nombre);
            Assert.Equal(28m, guardado.PrecioVenta);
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
