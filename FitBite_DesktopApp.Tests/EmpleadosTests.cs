using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Tests
{
    public class EmpleadosTests
    {
        [Fact]
        public async Task Empleado_AgregarModificarYDesactivar()
        {
            using var db = new TestDatabase();
            var service = new EmpleadoService(db.UowFactory);

            var empleado = await service.AgregarAsync(new Empleado
            {
                Nombre = "  Ana Lopez  ",
                Puesto = "  Cocina  ",
                Telefono = "  555-1234  "
            });

            Assert.True(empleado.Id > 0);
            Assert.True(empleado.Activo);
            Assert.Equal("Ana Lopez", empleado.Nombre);
            Assert.Equal("Cocina", empleado.Puesto);
            Assert.Equal("555-1234", empleado.Telefono);

            await service.ModificarAsync(new Empleado
            {
                Id = empleado.Id,
                Nombre = "Ana Maria Lopez",
                Puesto = "Caja",
                Activo = false // se ignora: el activo se cambia con Desactivar
            });

            var guardado = await service.ObtenerPorIdAsync(empleado.Id);
            Assert.NotNull(guardado);
            Assert.Equal("Ana Maria Lopez", guardado!.Nombre);
            Assert.Equal("Caja", guardado.Puesto);
            Assert.True(guardado.Activo);

            await service.DesactivarAsync(empleado.Id);
            Assert.Empty(await service.ObtenerTodosAsync());
            Assert.Single(await service.ObtenerTodosAsync(soloActivos: false));

            await service.ReactivarAsync(empleado.Id);
            Assert.Single(await service.ObtenerTodosAsync());
        }

        [Fact]
        public async Task Empleado_SinNombre_LanzaRegla()
        {
            using var db = new TestDatabase();
            var service = new EmpleadoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.AgregarAsync(new Empleado { Nombre = "   " }));
        }

        [Fact]
        public async Task Empleado_Inexistente_NoEncontrado()
        {
            using var db = new TestDatabase();
            var service = new EmpleadoService(db.UowFactory);

            await Assert.ThrowsAsync<NoEncontradoException>(() => service.DesactivarAsync(999));
            await Assert.ThrowsAsync<NoEncontradoException>(() =>
                service.ModificarAsync(new Empleado { Id = 999, Nombre = "Nadie" }));
        }

        [Fact]
        public async Task Asistencia_RegistraEntradaYSalida()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            var service = new AsistenciaService(db.UowFactory);
            var dia = new DateOnly(2026, 12, 17);

            var asistencia = await service.RegistrarAsistenciaAsync(
                empleado.Id, dia, new TimeOnly(9, 0), "  Puntual  ");

            Assert.True(asistencia.Id > 0);
            Assert.Equal(dia, asistencia.Fecha);
            Assert.Equal(new TimeOnly(9, 0), asistencia.HoraEntrada);
            Assert.Null(asistencia.HoraSalida);
            Assert.Equal("Puntual", asistencia.Notas);

            var conSalida = await service.RegistrarSalidaAsync(asistencia.Id, new TimeOnly(17, 30));
            Assert.Equal(new TimeOnly(17, 30), conSalida.HoraSalida);

            var lista = await service.ObtenerAsistenciasAsync(empleadoId: empleado.Id);
            var guardada = Assert.Single(lista);
            Assert.Equal("Ana", guardada.Empleado!.Nombre);
            Assert.Equal(new TimeOnly(17, 30), guardada.HoraSalida);
        }

        [Fact]
        public async Task Asistencia_DuplicadaElMismoDia_LanzaRegla()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            var service = new AsistenciaService(db.UowFactory);
            var dia = new DateOnly(2026, 12, 17);

            await service.RegistrarAsistenciaAsync(empleado.Id, dia, new TimeOnly(9, 0));

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarAsistenciaAsync(empleado.Id, dia, new TimeOnly(10, 0)));
            Assert.Contains("Ya hay una asistencia", ex.Message);
        }

        [Fact]
        public async Task Asistencia_EmpleadoInactivo_LanzaRegla()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            await new EmpleadoService(db.UowFactory).DesactivarAsync(empleado.Id);
            var service = new AsistenciaService(db.UowFactory);

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarAsistenciaAsync(empleado.Id, new DateOnly(2026, 12, 17)));
            Assert.Contains("inactivo", ex.Message);
        }

        [Fact]
        public async Task Asistencia_SalidaDosVecesOMenorQueEntrada_LanzaRegla()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            var service = new AsistenciaService(db.UowFactory);
            var asistencia = await service.RegistrarAsistenciaAsync(
                empleado.Id, new DateOnly(2026, 12, 17), new TimeOnly(9, 0));

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarSalidaAsync(asistencia.Id, new TimeOnly(8, 59)));

            await service.RegistrarSalidaAsync(asistencia.Id, new TimeOnly(17, 0));

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarSalidaAsync(asistencia.Id, new TimeOnly(18, 0)));
        }

        [Fact]
        public async Task Asistencia_FiltraPorEmpleadoYRangoDeFechas()
        {
            using var db = new TestDatabase();
            var ana = await db.CrearEmpleadoAsync("Ana");
            var luis = await db.CrearEmpleadoAsync("Luis");
            var service = new AsistenciaService(db.UowFactory);

            await service.RegistrarAsistenciaAsync(ana.Id, new DateOnly(2026, 12, 15), new TimeOnly(9, 0));
            await service.RegistrarAsistenciaAsync(ana.Id, new DateOnly(2026, 12, 17), new TimeOnly(9, 0));
            await service.RegistrarAsistenciaAsync(luis.Id, new DateOnly(2026, 12, 17), new TimeOnly(10, 0));

            Assert.Equal(3, (await service.ObtenerAsistenciasAsync()).Count);
            Assert.Equal(2, (await service.ObtenerAsistenciasAsync(empleadoId: ana.Id)).Count);

            var rango = await service.ObtenerAsistenciasAsync(
                desde: new DateOnly(2026, 12, 16), hasta: new DateOnly(2026, 12, 17));
            Assert.Equal(2, rango.Count);
            Assert.All(rango, a => Assert.Equal(new DateOnly(2026, 12, 17), a.Fecha));

            await Assert.ThrowsAsync<ReglaNegocioException>(() => service.ObtenerAsistenciasAsync(
                desde: new DateOnly(2026, 12, 18), hasta: new DateOnly(2026, 12, 17)));
        }

        [Fact]
        public async Task PagoEmpleado_GeneraGastoDeSalariosYApareceEnResumen()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync("Ana", "Cocina");
            var service = new PagoEmpleadoService(db.UowFactory);
            var dia = new DateOnly(2026, 12, 17);

            var pago = await service.RegistrarPagoAsync(empleado.Id, 1500.50m, dia, "  Quincena  ");

            Assert.True(pago.Id > 0);
            Assert.True(pago.FinanzaId > 0);
            Assert.Equal(1500.50m, pago.Monto);
            Assert.Equal(dia, pago.Fecha);
            Assert.Equal("Quincena", pago.Descripcion);

            var gasto = Assert.Single(await db.LeerFinanzasAsync());
            Assert.Equal(TipoMovimiento.Gasto, gasto.Tipo);
            Assert.Equal(1500.50m, gasto.Monto);
            Assert.Equal(dia, gasto.Fecha);
            Assert.Equal("Salarios", gasto.CategoriaFinanza!.Nombre);
            Assert.Contains("Pago a Ana", gasto.Descripcion);
            Assert.Contains("Quincena", gasto.Descripcion);

            var pagos = await service.ObtenerPagosAsync(empleadoId: empleado.Id, desde: dia, hasta: dia);
            var guardado = Assert.Single(pagos);
            Assert.Equal("Ana", guardado.Empleado!.Nombre);
            Assert.Equal(1500.50m, guardado.Monto);

            var resumen = await new FinanzaService(db.UowFactory).ObtenerResumenAsync(PeriodoResumen.Diario, dia);
            Assert.Equal(1500.50m, resumen.TotalGastos);
            Assert.Equal(-1500.50m, resumen.Balance);
        }

        [Fact]
        public async Task PagoEmpleado_MontoInvalidoOEmpleadoInexistente_LanzaError()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            var service = new PagoEmpleadoService(db.UowFactory);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarPagoAsync(empleado.Id, 0m));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarPagoAsync(empleado.Id, -10m));
            await Assert.ThrowsAsync<NoEncontradoException>(() =>
                service.RegistrarPagoAsync(999, 100m));
        }

        [Fact]
        public async Task PagoEmpleado_CategoriaSalariosInactiva_LanzaReglaYNoGuardaNada()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            var salariosId = await db.CategoriaFinanzaIdAsync(TipoMovimiento.Gasto, "Salarios");
            await new CategoriaFinanzaService(db.UowFactory).DesactivarAsync(salariosId);
            var service = new PagoEmpleadoService(db.UowFactory);

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                service.RegistrarPagoAsync(empleado.Id, 500m));

            Assert.Contains("Salarios", ex.Message);
            Assert.Empty(await service.ObtenerPagosAsync());
            Assert.Empty(await db.LeerFinanzasAsync());
        }

        [Fact]
        public async Task PagoEmpleado_AEmpleadoInactivo_SePermite()
        {
            using var db = new TestDatabase();
            var empleado = await db.CrearEmpleadoAsync();
            await new EmpleadoService(db.UowFactory).DesactivarAsync(empleado.Id);
            var service = new PagoEmpleadoService(db.UowFactory);

            var pago = await service.RegistrarPagoAsync(empleado.Id, 300m);

            Assert.True(pago.FinanzaId > 0);
            Assert.Single(await db.LeerFinanzasAsync());
        }
    }
}
