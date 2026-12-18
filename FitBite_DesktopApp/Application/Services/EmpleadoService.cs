using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Datos de los empleados. No se borran: se desactivan para conservar su historial.
    public class EmpleadoService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public EmpleadoService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<Empleado>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Empleados.ObtenerTodosAsync(soloActivos, ct);
        }

        public async Task<Empleado?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Empleados.ObtenerPorIdAsync(id, ct);
        }

        public async Task<Empleado> AgregarAsync(Empleado empleado, CancellationToken ct = default)
        {
            ValidarDatos(empleado);
            empleado.Id = 0;
            empleado.Activo = true;

            using var uow = _uowFactory.Create();
            await uow.Empleados.AgregarAsync(empleado, ct);
            await uow.SaveChangesAsync(ct);
            return empleado;
        }

        public async Task ModificarAsync(Empleado empleado, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(empleado);
            ValidarDatos(empleado);

            using var uow = _uowFactory.Create();
            var existente = await uow.Empleados.ObtenerPorIdAsync(empleado.Id, ct)
                ?? throw new NoEncontradoException("No se encontro el empleado que quieres modificar.");

            existente.Nombre = empleado.Nombre;
            existente.Puesto = empleado.Puesto;
            existente.Telefono = empleado.Telefono;
            // Activo no se cambia aqui: se usa DesactivarAsync/ReactivarAsync.

            await uow.SaveChangesAsync(ct);
        }

        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var empleado = await uow.Empleados.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el empleado que quieres desactivar.");

            empleado.Activo = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var empleado = await uow.Empleados.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el empleado que quieres reactivar.");

            empleado.Activo = true;
            await uow.SaveChangesAsync(ct);
        }

        private static void ValidarDatos(Empleado empleado)
        {
            ArgumentNullException.ThrowIfNull(empleado);

            if (string.IsNullOrWhiteSpace(empleado.Nombre))
                throw new ReglaNegocioException("El nombre del empleado es obligatorio.");

            empleado.Nombre = empleado.Nombre.Trim();
            empleado.Puesto = Limpiar(empleado.Puesto);
            empleado.Telefono = Limpiar(empleado.Telefono);
        }

        private static string? Limpiar(string? texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }
    }
}
