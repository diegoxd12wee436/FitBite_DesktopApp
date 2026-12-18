using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    public class FinanzaService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public FinanzaService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        // Registra un gasto o un ingreso extra hecho a mano.
        // Las ventas NO se registran aqui: se calculan desde la tabla Ventas.
        public async Task AgregarMovimientoFinanzaAsync(Finanza movimiento, CancellationToken ct = default)
        {
            if (movimiento == null)
                throw new ReglaNegocioException("El movimiento no puede estar vacio.");
            if (movimiento.Monto <= 0)
                throw new ReglaNegocioException("El monto debe ser mayor a cero.");
            if (movimiento.Tipo == TipoMovimiento.Gasto && movimiento.CategoriaGasto == null)
                throw new ReglaNegocioException("Si es un gasto debes elegir una categoria.");
            if (movimiento.Tipo == TipoMovimiento.Ingreso && movimiento.CategoriaGasto != null)
                throw new ReglaNegocioException("Si es un ingreso extra no debe llevar categoria de gasto.");

            using var uow = _uowFactory.Create();
            await uow.Finanzas.AgregarAsync(movimiento, ct);
            await uow.SaveChangesAsync(ct);
        }

        public async Task<List<Finanza>> VerMovimientosFinanzasAsync(PeriodoResumen periodo, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            // TODO (siguiente paso de finanzas): filtrar por el rango de fechas del periodo.
            return await uow.Finanzas.ObtenerTodosAsync(ct);
        }
    }
}
