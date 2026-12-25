using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class FinanzaServiceTests
    {
        [Fact]
        public async Task AgregarGasto_ConCategoriaDeGasto_SeGuarda()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Gasto, "Insumos");
            var service = new FinanzaService(db.UowFactory);

            await service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Gasto,
                Monto = 125.50m,
                Descripcion = "Leche y chocolate",
                CategoriaFinanzaId = categoriaId
            });

            var movimientos = await db.LeerFinanzasAsync();
            var guardado = Assert.Single(movimientos);
            Assert.Equal(125.50m, guardado.Monto);
            Assert.Equal("Insumos", guardado.CategoriaFinanza!.Nombre);
        }

        [Fact]
        public async Task AgregarIngresoExtra_ConCategoriaDeIngreso_SeGuarda()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Ingreso, "Ingresos extra");
            var service = new FinanzaService(db.UowFactory);

            await service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Ingreso,
                Monto = 50m,
                CategoriaFinanzaId = categoriaId
            });

            var guardado = Assert.Single(await db.LeerFinanzasAsync());
            Assert.Equal(TipoMovimiento.Ingreso, guardado.Tipo);
            Assert.Equal(50m, guardado.Monto);
        }

        [Fact]
        public async Task AgregarGasto_ConCategoriaDeIngreso_LanzaRegla()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Ingreso, "Ingresos extra");
            var service = new FinanzaService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Gasto,
                Monto = 10m,
                CategoriaFinanzaId = categoriaId
            }));
            Assert.Empty(await db.LeerFinanzasAsync());
        }

        [Fact]
        public async Task AgregarMovimiento_MontoCero_LanzaRegla()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Gasto, "Insumos");
            var service = new FinanzaService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Gasto,
                Monto = 0m,
                CategoriaFinanzaId = categoriaId
            }));
        }

        [Fact]
        public async Task AgregarMovimiento_CategoriaInactiva_LanzaRegla()
        {
            using var db = new TestDatabase();
            var categoriaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Gasto, "Insumos");
            var categorias = new CategoriaFinanzaService(db.UowFactory);
            await categorias.DesactivarAsync(categoriaId);

            var service = new FinanzaService(db.UowFactory);
            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Gasto,
                Monto = 10m,
                CategoriaFinanzaId = categoriaId
            }));
            Assert.Contains("inactiva", ex.Message);
        }

        [Fact]
        public async Task AgregarMovimiento_CategoriaInexistente_LanzaRegla()
        {
            using var db = new TestDatabase();
            var service = new FinanzaService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Gasto,
                Monto = 10m,
                CategoriaFinanzaId = 999
            }));
        }
    }
}
