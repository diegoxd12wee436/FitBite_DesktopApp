using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Pagos a empleados. Cada pago crea en la misma transaccion un gasto "Salarios"
    // en Finanzas, asi el pago se refleja en los reportes sin capturarlo dos veces.
    public class PagoEmpleadoService
    {
        public const string CategoriaSalarios = "Salarios";

        private readonly IUnitOfWorkFactory _uowFactory;

        public PagoEmpleadoService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<PagoEmpleado> RegistrarPagoAsync(
            int empleadoId,
            decimal monto,
            DateOnly? fecha = null,
            string? descripcion = null,
            CancellationToken ct = default)
        {
            if (monto <= 0)
                throw new ReglaNegocioException("El monto del pago debe ser mayor a cero.");

            var dia = fecha ?? DateOnly.FromDateTime(DateTime.Now);
            string? nota = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();

            using var uow = _uowFactory.Create();
            var empleado = await uow.Empleados.ObtenerPorIdAsync(empleadoId, ct)
                ?? throw new NoEncontradoException("No se encontro el empleado.");

            var categoria = await uow.CategoriasFinanza.ObtenerPorNombreAsync(CategoriaSalarios, TipoMovimiento.Gasto, ct)
                ?? throw new ReglaNegocioException("No existe la categoria de gasto 'Salarios'. Crea una para registrar pagos de empleados.");

            if (!categoria.Activo)
                throw new ReglaNegocioException("La categoria de gasto 'Salarios' esta inactiva. Reactivala para registrar pagos.");

            string descripcionGasto = nota == null
                ? $"Pago a {empleado.Nombre}"
                : $"Pago a {empleado.Nombre}: {nota}";

            var gasto = new Finanza
            {
                Fecha = dia,
                Tipo = TipoMovimiento.Gasto,
                Monto = monto,
                Descripcion = descripcionGasto,
                CategoriaFinanzaId = categoria.Id
            };

            var pago = new PagoEmpleado
            {
                EmpleadoId = empleadoId,
                Fecha = dia,
                Monto = monto,
                Descripcion = nota,
                Finanza = gasto
            };

            // Un solo SaveChanges = un solo commit: o se guardan pago y gasto, o no se guarda nada.
            await uow.PagosEmpleados.AgregarAsync(pago, ct);
            await uow.SaveChangesAsync(ct);
            return pago;
        }

        public async Task<List<PagoEmpleado>> ObtenerPagosAsync(
            int? empleadoId = null,
            DateOnly? desde = null,
            DateOnly? hasta = null,
            CancellationToken ct = default)
        {
            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
                throw new ReglaNegocioException("La fecha inicial no puede ser mayor que la final.");

            using var uow = _uowFactory.Create();
            return await uow.PagosEmpleados.ObtenerPagosAsync(empleadoId, desde, hasta, ct);
        }
    }
}
