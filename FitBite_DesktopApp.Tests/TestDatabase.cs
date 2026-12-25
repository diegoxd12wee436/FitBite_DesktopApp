using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitBite_DesktopApp.Tests
{
    // Base SQLite real en un archivo temporal por prueba, con las migraciones aplicadas.
    // Se usa archivo y no ":memory:" porque cada UnitOfWork abre su propia conexion.
    public sealed class TestDatabase : IDisposable
    {
        private readonly string _ruta;
        private readonly ServiceProvider _provider;

        public IUnitOfWorkFactory UowFactory { get; }
        public string Ruta => _ruta;

        public TestDatabase()
        {
            _ruta = Path.Combine(Path.GetTempPath(), $"fitbite_test_{Guid.NewGuid():N}.db");

            var services = new ServiceCollection();
            services.AddInfrastructure(_ruta);
            _provider = services.BuildServiceProvider();

            using (var scope = _provider.CreateScope())
            {
                var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<FitBiteDBContext>>();
                using var db = factory.CreateDbContext();
                db.Database.Migrate();
            }

            UowFactory = _provider.GetRequiredService<IUnitOfWorkFactory>();
        }

        // Datos de apoyo para las pruebas
        public async Task<Categoria> CrearCategoriaAsync(string nombre = "General")
        {
            using var uow = UowFactory.Create();
            var existentes = await uow.Categorias.ObtenerTodasAsync(soloActivas: false);
            var existente = existentes.FirstOrDefault(c => string.Equals(c.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
            if (existente != null)
            {
                return existente;
            }

            var categoria = new Categoria { Nombre = nombre, Activo = true };
            await uow.Categorias.AgregarAsync(categoria);
            await uow.SaveChangesAsync();
            return categoria;
        }

        public async Task<Producto> CrearProductoAsync(
            int categoriaId,
            string nombre = "Producto",
            decimal precio = 10m,
            decimal stock = 10m,
            decimal costo = 0m,
            decimal stockMinimo = 0m,
            bool activo = true)
        {
            using var uow = UowFactory.Create();
            var producto = new Producto
            {
                Nombre = nombre,
                StockActual = stock,
                StockMinimo = stockMinimo,
                Activo = activo,
                CategoriaId = categoriaId
            };

            var localizaciones = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: true);
            foreach (var localizacion in localizaciones)
            {
                producto.Localizaciones.Add(new ProductoLocalizacion
                {
                    LocalizacionId = localizacion.Id,
                    Costo = costo,
                    Precio = precio,
                    Disponible = true
                });
            }

            await uow.Productos.AgregarAsync(producto);
            await uow.SaveChangesAsync();
            return producto;
        }

        public async Task<Empleado> CrearEmpleadoAsync(string nombre = "Ana", string? puesto = "Cocina")
        {
            using var uow = UowFactory.Create();
            var empleado = new Empleado { Nombre = nombre, Puesto = puesto, Activo = true };
            await uow.Empleados.AgregarAsync(empleado);
            await uow.SaveChangesAsync();
            return empleado;
        }

        public async Task<Producto?> LeerProductoAsync(int id)
        {
            using var uow = UowFactory.Create();
            return await uow.Productos.ObtenerPorIdAsync(id);
        }

        public async Task<int> MetodoPagoPredeterminadoIdAsync()
        {
            using var uow = UowFactory.Create();
            var metodo = await uow.MetodosPago.ObtenerPredeterminadoAsync();
            Assert.NotNull(metodo);
            return metodo!.Id;
        }

        public async Task<int> CategoriaFinanzaIdAsync(TipoMovimiento tipo, string nombre)
        {
            using var uow = UowFactory.Create();
            var categorias = await uow.CategoriasFinanza.ObtenerTodasAsync(soloActivas: true, tipo);
            var categoria = categorias.FirstOrDefault(c => string.Equals(c.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(categoria);
            return categoria!.Id;
        }

        public async Task<List<Finanza>> LeerFinanzasAsync()
        {
            using var uow = UowFactory.Create();
            return await uow.Finanzas.ObtenerTodosAsync();
        }

        public void Dispose()
        {
            _provider.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_ruta))
            {
                File.Delete(_ruta);
            }
        }
    }
}
