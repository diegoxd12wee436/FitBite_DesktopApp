using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class FinanzasPeriodoTests
    {
        [Fact]
        public void Periodos_CalculanRangoDeCadaTipo()
        {
            var jueves = new DateOnly(2026, 12, 17);

            Assert.Equal((jueves, jueves), Periodos.ObtenerRango(PeriodoResumen.Diario, jueves));
            // La semana va de lunes 14 a domingo 20.
            Assert.Equal((new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20)),
                Periodos.ObtenerRango(PeriodoResumen.Semanal, jueves));
            Assert.Equal((new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20)),
                Periodos.ObtenerRango(PeriodoResumen.Semanal, new DateOnly(2026, 12, 20)));
            Assert.Equal((new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20)),
                Periodos.ObtenerRango(PeriodoResumen.Semanal, new DateOnly(2026, 12, 14)));
            Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)),
                Periodos.ObtenerRango(PeriodoResumen.Mensual, jueves));
            Assert.Equal((new DateOnly(2024, 2, 1), new DateOnly(2024, 2, 29)),
                Periodos.ObtenerRango(PeriodoResumen.Mensual, new DateOnly(2024, 2, 10)));
            Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)),
                Periodos.ObtenerRango(PeriodoResumen.Anual, jueves));
        }

        [Fact]
        public void Periodos_PeriodoInvalido_LanzaRegla()
        {
            Assert.Throws<ReglaNegocioException>(() =>
                Periodos.ObtenerRango((PeriodoResumen)99, new DateOnly(2026, 12, 17)));
        }

        [Fact]
        public async Task Resumen_FiltraPorPeriodoYExcluyeAnuladas()
        {
            using var db = new TestDatabase();
            var insumos = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Gasto, "Insumos");
            var extra = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Ingreso, "Ingresos extra");

            async Task VentaAsync(DateOnly fecha, decimal total, bool anulada = false)
            {
                using var uow = db.UowFactory.Create();
                await uow.Ventas.AgregarAsync(new Venta
                {
                    Fecha = fecha,
                    FechaHora = fecha.ToDateTime(new TimeOnly(12, 0)),
                    Total = total,
                    MetodoPagoId = 1,
                    Anulada = anulada
                });
                await uow.SaveChangesAsync();
            }

            async Task FinanzaAsync(DateOnly fecha, TipoMovimiento tipo, decimal monto, int categoriaId)
            {
                using var uow = db.UowFactory.Create();
                await uow.Finanzas.AgregarAsync(new Finanza
                {
                    Fecha = fecha,
                    Tipo = tipo,
                    Monto = monto,
                    CategoriaFinanzaId = categoriaId
                });
                await uow.SaveChangesAsync();
            }

            var d17 = new DateOnly(2026, 12, 17);
            await VentaAsync(d17, 75m);              // hoy
            await VentaAsync(d17, 25m, anulada: true); // anulada: no cuenta
            await VentaAsync(new DateOnly(2026, 12, 14), 40m); // lunes de la misma semana
            await VentaAsync(new DateOnly(2026, 12, 21), 60m); // otra semana, mismo mes
            await VentaAsync(new DateOnly(2026, 1, 5), 5m);    // otro mes, mismo anio
            await VentaAsync(new DateOnly(2025, 12, 17), 500m); // otro anio

            await FinanzaAsync(d17, TipoMovimiento.Gasto, 30m, insumos);
            await FinanzaAsync(d17, TipoMovimiento.Ingreso, 50m, extra);
            await FinanzaAsync(new DateOnly(2026, 12, 14), TipoMovimiento.Gasto, 10m, insumos);
            await FinanzaAsync(new DateOnly(2026, 12, 21), TipoMovimiento.Ingreso, 20m, extra);
            await FinanzaAsync(new DateOnly(2026, 3, 1), TipoMovimiento.Ingreso, 7m, extra);
            await FinanzaAsync(new DateOnly(2025, 12, 17), TipoMovimiento.Gasto, 100m, insumos);

            var service = new FinanzaService(db.UowFactory);

            var diario = await service.ObtenerResumenAsync(PeriodoResumen.Diario, d17);
            Assert.Equal(d17, diario.Desde);
            Assert.Equal(d17, diario.Hasta);
            Assert.Equal(75m, diario.TotalVentas);
            Assert.Equal(50m, diario.TotalIngresosExtra);
            Assert.Equal(30m, diario.TotalGastos);
            Assert.Equal(125m, diario.TotalIngresos);
            Assert.Equal(95m, diario.Balance);

            var semanal = await service.ObtenerResumenAsync(PeriodoResumen.Semanal, d17);
            Assert.Equal(new DateOnly(2026, 12, 14), semanal.Desde);
            Assert.Equal(new DateOnly(2026, 12, 20), semanal.Hasta);
            Assert.Equal(115m, semanal.TotalVentas);
            Assert.Equal(50m, semanal.TotalIngresosExtra);
            Assert.Equal(40m, semanal.TotalGastos);
            Assert.Equal(125m, semanal.Balance);

            var mensual = await service.ObtenerResumenAsync(PeriodoResumen.Mensual, d17);
            Assert.Equal(175m, mensual.TotalVentas);
            Assert.Equal(70m, mensual.TotalIngresosExtra);
            Assert.Equal(40m, mensual.TotalGastos);
            Assert.Equal(205m, mensual.Balance);

            var anual = await service.ObtenerResumenAsync(PeriodoResumen.Anual, d17);
            Assert.Equal(180m, anual.TotalVentas);
            Assert.Equal(77m, anual.TotalIngresosExtra);
            Assert.Equal(40m, anual.TotalGastos);
            Assert.Equal(217m, anual.Balance);

            var movimientosDiarios = await service.VerMovimientosFinanzasAsync(PeriodoResumen.Diario, d17);
            Assert.Equal(2, movimientosDiarios.Count);
            Assert.All(movimientosDiarios, m => Assert.NotNull(m.CategoriaFinanza));

            Assert.Equal(3, (await service.VerMovimientosFinanzasAsync(PeriodoResumen.Semanal, d17)).Count);
            Assert.Equal(4, (await service.VerMovimientosFinanzasAsync(PeriodoResumen.Mensual, d17)).Count);
            Assert.Equal(5, (await service.VerMovimientosFinanzasAsync(PeriodoResumen.Anual, d17)).Count);
        }

        [Fact]
        public async Task Resumen_IntegraVentaRealYAnulada()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin", precio: 25m, stock: 10m);
            var metodoId = await db.MetodoPagoPredeterminadoIdAsync();
            var ventas = new VentaService(db.UowFactory);
            var finanzas = new FinanzaService(db.UowFactory);

            await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 3m } }, metodoId);

            var anulada = await ventas.VentaARealizarAsync(
                new List<Carrito> { new() { IdProducto = pudin.Id, Cantidad = 1m } }, metodoId);
            await ventas.AnularVentaAsync(anulada.Id);

            await finanzas.AgregarMovimientoFinanzaAsync(new Finanza
            {
                Tipo = TipoMovimiento.Ingreso,
                Monto = 10m,
                CategoriaFinanzaId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Ingreso, "Ingresos extra")
            });

            var hoy = DateOnly.FromDateTime(DateTime.Now);
            var resumen = await finanzas.ObtenerResumenAsync(PeriodoResumen.Diario);
            Assert.Equal(hoy, resumen.Desde);
            Assert.Equal(75m, resumen.TotalVentas);
            Assert.Equal(10m, resumen.TotalIngresosExtra);
            Assert.Equal(0m, resumen.TotalGastos);
            Assert.Equal(85m, resumen.Balance);
        }
    }
}
