using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace FitBite_DesktopApp.Tests
{
    // Simula una base creada con la version anterior (enums y dinero en double)
    // para comprobar que CatalogosYDineroEnCentavos convierte los datos sin perderlos.
    public class MigracionDatosTests
    {
        [Fact]
        public async Task Migracion_ConvierteDineroYEnumsConservandoDatos()
        {
            string ruta = Path.Combine(Path.GetTempPath(), $"fitbite_legacy_{Guid.NewGuid():N}.db");
            var services = new ServiceCollection();
            services.AddInfrastructure(ruta);
            using var provider = services.BuildServiceProvider();

            try
            {
                using (var scope = provider.CreateScope())
                {
                    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<FitBiteDBContext>>();
                    using var db = factory.CreateDbContext();
                    var migrator = db.GetService<IMigrator>();

                    // Solo hasta la version anterior a los catalogos.
                    await migrator.MigrateAsync("20261207025039_ActualizacionDateOnly");

                    await db.Database.ExecuteSqlRawAsync(@"
INSERT INTO Categorias (Id, NombreCategoria, Activo) VALUES (1, 'Pudines', 1);
INSERT INTO Productos (Id, Nombre, CostoUnitario, PrecioVenta, StockActual, StockMinimo, Activo, UnidadMedida, CategoriaId)
    VALUES (1, 'Pudin', 8.25, 25.50, 10, 2, 1, 'pieza', 1);
INSERT INTO Ventas (Id, Fecha, Total, MetodoPagoVenta, Anulada)
    VALUES (1, '2026-12-01', 51.0, 1, 0);
INSERT INTO DetallesVentas (Id, PrecioUnitario, Cantidad, SubTotal, VentaId, ProductoId, ProductosId)
    VALUES (1, 25.50, 2, 51.0, 1, 1, NULL);
INSERT INTO MovimientosInventario (Id, Tipo, Cantidad, Motivo, Fecha, ProductoId, ProductosId)
    VALUES (1, 1, 2, 'Venta', '2026-12-01', 1, NULL);
INSERT INTO Finanzas (Id, Fecha, Tipo, Monto, Descripcion, CategoriaGasto)
    VALUES (1, '2026-12-01', 0, 12.50, 'Insumos', 4);
INSERT INTO Finanzas (Id, Fecha, Tipo, Monto, Descripcion, CategoriaGasto)
    VALUES (2, '2026-12-01', 1, 30.25, 'Extra', NULL);");

                    await migrator.MigrateAsync();
                }

                var uowFactory = provider.GetRequiredService<IUnitOfWorkFactory>();
                using var uow = uowFactory.Create();

                var producto = await uow.Productos.ObtenerPorIdAsync(1);
                Assert.NotNull(producto);
                var precioBase = producto!.ObtenerPrecioLocalizacion(1);
                Assert.NotNull(precioBase);
                Assert.Equal(25.50m, precioBase!.Precio);
                Assert.Equal(8.25m, precioBase.Costo);
                Assert.True(precioBase.Disponible);
                var precioManagua = producto.ObtenerPrecioLocalizacion(2);
                Assert.NotNull(precioManagua);
                Assert.Equal(25.50m, precioManagua!.Precio);
                Assert.Equal(8.25m, precioManagua.Costo);
                Assert.True(precioManagua.Disponible);
                Assert.Equal("Pudines", (await uow.Categorias.ObtenerPorIdAsync(1))!.Nombre);
                var localizaciones = await uow.Localizaciones.ObtenerTodasAsync(false);
                Assert.Equal(2, localizaciones.Count);
                Assert.Equal("Jinotepe", localizaciones.Single(l => l.EsBase).Nombre);
                Assert.Contains(localizaciones, l => l.Nombre == "Managua" && l.Activa);

                var venta = await uow.Ventas.ObtenerPorIdConDetallesAsync(1);
                Assert.NotNull(venta);
                Assert.Equal(51.00m, venta!.Total);
                Assert.Equal(1, venta.LocalizacionId);
                Assert.Equal(new DateOnly(2026, 12, 1), DateOnly.FromDateTime(venta.FechaHora));
                Assert.Equal("Tarjeta", (await uow.MetodosPago.ObtenerPorIdAsync(venta.MetodoPagoId))!.Nombre);
                Assert.Equal(25.50m, venta.Detalles[0].PrecioUnitario);
                Assert.Equal(51.00m, venta.Detalles[0].SubTotal);

                var finanzas = await uow.Finanzas.ObtenerTodosAsync();
                Assert.Equal(2, finanzas.Count);
                var gasto = finanzas.Single(f => f.Tipo == TipoMovimiento.Gasto);
                Assert.Equal(12.50m, gasto.Monto);
                Assert.Equal("Insumos", gasto.CategoriaFinanza!.Nombre);
                var ingreso = finanzas.Single(f => f.Tipo == TipoMovimiento.Ingreso);
                Assert.Equal(30.25m, ingreso.Monto);
                Assert.Equal("Ingresos extra", ingreso.CategoriaFinanza!.Nombre);

                // En SQLite el dinero queda guardado como centavos enteros.
                using var scope2 = provider.CreateScope();
                var factory2 = scope2.ServiceProvider.GetRequiredService<IDbContextFactory<FitBiteDBContext>>();
                using var db2 = factory2.CreateDbContext();
                var conn = (SqliteConnection)db2.Database.GetDbConnection();
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT typeof(Precio), Precio FROM ProductosLocalizacion WHERE ProductoId = 1 AND LocalizacionId = 1";
                using var reader = await cmd.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal("integer", reader.GetString(0));
                Assert.Equal(2550L, reader.GetInt64(1));
                await reader.CloseAsync();

                cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Productos') WHERE name IN ('CostoUnitario', 'PrecioVenta')";
                Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync())!);
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                if (File.Exists(ruta))
                {
                    File.Delete(ruta);
                }
            }
        }
    }
}
