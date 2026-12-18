using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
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
        // Las ventas NO se registran aqui: se calculan desde la tabla Ventas para no duplicar.
        public async Task AgregarMovimientoFinanzaAsync(Finanza movimiento, CancellationToken ct = default)
        {
            if (movimiento == null)
                throw new ReglaNegocioException("El movimiento no puede estar vacio.");
            if (movimiento.Monto <= 0)
                throw new ReglaNegocioException("El monto debe ser mayor a cero.");
            if (!Enum.IsDefined(movimiento.Tipo))
                throw new ReglaNegocioException("El tipo de movimiento no es valido.");

            using var uow = _uowFactory.Create();

            // La categoria sale de la tabla editable y debe ser del mismo tipo que el movimiento.
            var categoria = await uow.CategoriasFinanza.ObtenerPorIdAsync(movimiento.CategoriaFinanzaId, ct)
                ?? throw new ReglaNegocioException("Selecciona una categoria valida para el movimiento.");

            if (!categoria.Activo)
                throw new ReglaNegocioException($"La categoria '{categoria.Nombre}' esta inactiva.");
            if (categoria.Tipo != movimiento.Tipo)
                throw new ReglaNegocioException(
                    $"La categoria '{categoria.Nombre}' no corresponde a un {(movimiento.Tipo == TipoMovimiento.Gasto ? "gasto" : "ingreso")}.");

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
