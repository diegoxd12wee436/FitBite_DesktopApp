using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Registro de asistencia: entrada, salida y consulta por empleado o rango de fechas.
    public class AsistenciaService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public AsistenciaService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<AsistenciaEmpleado> RegistrarAsistenciaAsync(
            int empleadoId,
            DateOnly? fecha = null,
            TimeOnly? horaEntrada = null,
            string? notas = null,
            CancellationToken ct = default)
        {
            var dia = fecha ?? DateOnly.FromDateTime(DateTime.Now);

            using var uow = _uowFactory.Create();
            var empleado = await uow.Empleados.ObtenerPorIdAsync(empleadoId, ct)
                ?? throw new NoEncontradoException("No se encontro el empleado.");

            if (!empleado.Activo)
                throw new ReglaNegocioException($"El empleado '{empleado.Nombre}' esta inactivo y no puede registrar asistencia.");

            if (await uow.Asistencias.ExisteEnFechaAsync(empleadoId, dia, ct))
                throw new ReglaNegocioException($"Ya hay una asistencia registrada para '{empleado.Nombre}' el {dia:dd/MM/yyyy}.");

            var asistencia = new AsistenciaEmpleado
            {
                EmpleadoId = empleadoId,
                Fecha = dia,
                HoraEntrada = horaEntrada ?? TimeOnly.FromDateTime(DateTime.Now),
                Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim()
            };

            await uow.Asistencias.AgregarAsync(asistencia, ct);
            await uow.SaveChangesAsync(ct);
            return asistencia;
        }

        public async Task<AsistenciaEmpleado> RegistrarSalidaAsync(
            int asistenciaId,
            TimeOnly? horaSalida = null,
            CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var asistencia = await uow.Asistencias.ObtenerPorIdAsync(asistenciaId, ct)
                ?? throw new NoEncontradoException("No se encontro la asistencia.");

            if (asistencia.HoraSalida.HasValue)
                throw new ReglaNegocioException("La salida de esta asistencia ya fue registrada.");

            var salida = horaSalida ?? TimeOnly.FromDateTime(DateTime.Now);
            if (asistencia.HoraEntrada.HasValue && salida < asistencia.HoraEntrada.Value)
                throw new ReglaNegocioException("La hora de salida no puede ser menor que la hora de entrada.");

            asistencia.HoraSalida = salida;
            await uow.SaveChangesAsync(ct);
            return asistencia;
        }

        public async Task<List<AsistenciaEmpleado>> ObtenerAsistenciasAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default)
        {
            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
                throw new ReglaNegocioException("La fecha inicial no puede ser mayor que la final.");

            using var uow = _uowFactory.Create();
            return await uow.Asistencias.ObtenerAsistenciasAsync(empleadoId, desde, hasta, ct);
        }
    }
}
