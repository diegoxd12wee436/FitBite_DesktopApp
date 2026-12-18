using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class EncargosTests
    {
        private static Encargo NuevoEncargo(
            string cliente = "Sra. Maria",
            string descripcion = "Dos docenas de gelatinas",
            decimal cantidad = 2m,
            decimal precio = 450m,
            DateOnly? fechaPedido = null,
            DateOnly? fechaEntrega = null)
        {
            return new Encargo
            {
                Cliente = cliente,
                Telefono = "555-0000",
                Descripcion = descripcion,
                Cantidad = cantidad,
                PrecioTotal = precio,
                FechaPedido = fechaPedido ?? new DateOnly(2026, 12, 17),
                FechaEntrega = fechaEntrega
            };
        }

        [Fact]
        public async Task AgregarEncargo_NacePendienteYConDatosLimpios()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);

            var encargo = await service.AgregarAsync(new Encargo
            {
                Cliente = "  Sra. Maria  ",
                Telefono = "  555-1234  ",
                Descripcion = "  Gelatinas de fresa  ",
                Notas = "   ",
                Cantidad = 3m,
                PrecioTotal = 300m,
                FechaPedido = new DateOnly(2026, 12, 17),
                FechaEntrega = new DateOnly(2026, 12, 20),
                Estado = EstadoEncargo.Entregado // se ignora: siempre nace pendiente
            });

            Assert.True(encargo.Id > 0);
            Assert.Equal(EstadoEncargo.Pendiente, encargo.Estado);
            Assert.Equal("Sra. Maria", encargo.Cliente);
            Assert.Equal("555-1234", encargo.Telefono);
            Assert.Equal("Gelatinas de fresa", encargo.Descripcion);
            Assert.Null(encargo.Notas);
            Assert.Null(encargo.FinanzaId);

            var guardado = Assert.Single(await service.ObtenerTodosAsync());
            Assert.Equal(EstadoEncargo.Pendiente, guardado.Estado);
        }

        [Fact]
        public async Task AgregarEncargo_DatosInvalidos_LanzanRegla()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(NuevoEncargo(cliente: "  ")));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(NuevoEncargo(descripcion: "  ")));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(NuevoEncargo(cantidad: 0m)));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(NuevoEncargo(precio: -5m)));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(NuevoEncargo(
                    fechaPedido: new DateOnly(2026, 12, 20),
                    fechaEntrega: new DateOnly(2026, 12, 19))));
        }

        [Fact]
        public async Task ModificarEncargo_SoloPendientes()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);
            var encargo = await service.AgregarAsync(NuevoEncargo());

            var editado = NuevoEncargo(
                descripcion: "Tres docenas de gelatinas",
                cantidad: 3m,
                precio: 600m,
                fechaEntrega: new DateOnly(2026, 12, 22));
            editado.Id = encargo.Id;
            editado.Notas = "Sin azucar";
            await service.ModificarAsync(editado);

            var guardado = Assert.Single(await service.ObtenerTodosAsync());
            Assert.Equal("Tres docenas de gelatinas", guardado.Descripcion);
            Assert.Equal(3m, guardado.Cantidad);
            Assert.Equal(600m, guardado.PrecioTotal);
            Assert.Equal(new DateOnly(2026, 12, 22), guardado.FechaEntrega);
            Assert.Equal("Sin azucar", guardado.Notas);

            await service.CancelarAsync(encargo.Id);
            editado.Estado = EstadoEncargo.Pendiente;
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.ModificarAsync(editado));
        }

        [Fact]
        public async Task EntregarEncargo_GeneraIngresoEnFinanzasYNoTocaStock()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var producto = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 5m);
            var inventario = new InventarioService(db.UowFactory);
            Assert.Empty(await inventario.ObtenerHistorialAsync(productoId: producto.Id));

            var service = new EncargoService(db.UowFactory);
            var encargo = await service.AgregarAsync(NuevoEncargo(
                precio: 450m, fechaPedido: new DateOnly(2026, 12, 17)));

            var entregado = await service.EntregarAsync(encargo.Id, new DateOnly(2026, 12, 20));

            Assert.Equal(EstadoEncargo.Entregado, entregado.Estado);
            Assert.Equal(new DateOnly(2026, 12, 20), entregado.FechaEntrega);
            Assert.NotNull(entregado.FinanzaId);
            Assert.True(entregado.FinanzaId > 0);

            var ingreso = Assert.Single(await db.LeerFinanzasAsync());
            Assert.Equal(TipoMovimiento.Ingreso, ingreso.Tipo);
            Assert.Equal(450m, ingreso.Monto);
            Assert.Equal(new DateOnly(2026, 12, 20), ingreso.Fecha);
            Assert.Equal("Encargos", ingreso.CategoriaFinanza!.Nombre);
            Assert.Contains("Sra. Maria", ingreso.Descripcion);
            Assert.Contains("gelatinas", ingreso.Descripcion);

            var resumen = await new FinanzaService(db.UowFactory).ObtenerResumenAsync(
                PeriodoResumen.Diario, new DateOnly(2026, 12, 20));
            Assert.Equal(0m, resumen.TotalVentas);
            Assert.Equal(450m, resumen.TotalIngresosExtra);
            Assert.Equal(0m, resumen.TotalGastos);
            Assert.Equal(450m, resumen.TotalIngresos);
            Assert.Equal(450m, resumen.Balance);

            // El encargo no descuenta stock ni deja movimientos de inventario.
            Assert.Equal(5m, (await db.LeerProductoAsync(producto.Id))!.StockActual);
            Assert.Empty(await inventario.ObtenerHistorialAsync(productoId: producto.Id));

            // No se puede entregar dos veces ni cancelar ya entregado.
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.EntregarAsync(encargo.Id));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.CancelarAsync(encargo.Id));
            Assert.Single(await db.LeerFinanzasAsync());
        }

        [Fact]
        public async Task EntregarEncargo_SinPrecioNoCreaFinanza()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);
            var encargo = await service.AgregarAsync(NuevoEncargo(precio: 0m));

            var entregado = await service.EntregarAsync(encargo.Id, new DateOnly(2026, 12, 20));

            Assert.Equal(EstadoEncargo.Entregado, entregado.Estado);
            Assert.Null(entregado.FinanzaId);
            Assert.Empty(await db.LeerFinanzasAsync());
        }

        [Fact]
        public async Task EntregarEncargo_CategoriaEncargosInactiva_LanzaReglaYNoCambiaEstado()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Ingreso, "Encargos");
            await new CategoriaFinanzaService(db.UowFactory).DesactivarAsync(categoriaId);

            var service = new EncargoService(db.UowFactory);
            var encargo = await service.AgregarAsync(NuevoEncargo(precio: 450m));

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.EntregarAsync(encargo.Id, new DateOnly(2026, 12, 20)));
            Assert.Contains("Encargos", ex.Message);

            Assert.Empty(await db.LeerFinanzasAsync());
            var guardado = Assert.Single(await service.ObtenerTodosAsync());
            Assert.Equal(EstadoEncargo.Pendiente, guardado.Estado);
            Assert.Null(guardado.FinanzaId);
        }

        [Fact]
        public async Task CancelarEncargo_GuardaMotivoYNoSePuedeRepetir()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);
            var encargo = await service.AgregarAsync(NuevoEncargo());

            var cancelado = await service.CancelarAsync(encargo.Id, "  El cliente desistio  ");

            Assert.Equal(EstadoEncargo.Cancelado, cancelado.Estado);
            Assert.Equal("Cancelado: El cliente desistio", cancelado.Notas);
            Assert.Empty(await db.LeerFinanzasAsync());

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.CancelarAsync(encargo.Id));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.EntregarAsync(encargo.Id));
        }

        [Fact]
        public async Task Encargos_FiltranPorEstadoYEstadoInvalidoLanzaRegla()
        {
            using var db = new TestDatabase();
            var service = new EncargoService(db.UowFactory);
            var pendiente = await service.AgregarAsync(NuevoEncargo(cliente: "Pendiente"));
            var entregado = await service.AgregarAsync(NuevoEncargo(cliente: "Entregado"));
            var cancelado = await service.AgregarAsync(NuevoEncargo(cliente: "Cancelado"));
            await service.EntregarAsync(entregado.Id, new DateOnly(2026, 12, 20));
            await service.CancelarAsync(cancelado.Id);

            Assert.Equal(3, (await service.ObtenerTodosAsync()).Count);
            Assert.Equal(pendiente.Id, Assert.Single(await service.ObtenerTodosAsync(EstadoEncargo.Pendiente)).Id);
            Assert.Equal(entregado.Id, Assert.Single(await service.ObtenerTodosAsync(EstadoEncargo.Entregado)).Id);
            Assert.Equal(cancelado.Id, Assert.Single(await service.ObtenerTodosAsync(EstadoEncargo.Cancelado)).Id);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.ObtenerTodosAsync((EstadoEncargo)99));
        }
    }
}
