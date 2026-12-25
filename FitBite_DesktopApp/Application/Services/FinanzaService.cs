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

        // Movimientos manuales (gastos e ingresos extra) dentro del periodo.
        public async Task<List<Finanza>> VerMovimientosFinanzasAsync(
            PeriodoResumen periodo,
            DateOnly? fechaReferencia = null,
            CancellationToken ct = default)
        {
            var (desde, hasta) = Periodos.ObtenerRango(periodo, fechaReferencia);

            using var uow = _uowFactory.Create();
            return await uow.Finanzas.ObtenerEnRangoAsync(desde, hasta, ct);
        }

        // Resumen calculado: ventas no anuladas + ingresos extra - gastos.
        // Las ventas salen de la tabla Ventas y los demas movimientos de Finanzas,
        // asi no se duplica ningun ingreso.
        public Task<ResumenFinanzas> ObtenerResumenAsync(
            PeriodoResumen periodo,
            DateOnly? fechaReferencia = null,
            CancellationToken ct = default) =>
            ObtenerResumenAsync(periodo, fechaReferencia, localizacionId: null, ct);

        // Con localizacionId solo se suman las ventas de esa region; los gastos e ingresos
        // manuales no tienen region y se consideran del negocio completo.
        public async Task<ResumenFinanzas> ObtenerResumenAsync(
            PeriodoResumen periodo,
            DateOnly? fechaReferencia,
            int? localizacionId,
            CancellationToken ct = default)
        {
            var (desde, hasta) = Periodos.ObtenerRango(periodo, fechaReferencia);

            using var uow = _uowFactory.Create();
            var ventas = await uow.Ventas.ObtenerEnRangoAsync(desde, hasta, incluirAnuladas: false, ct);
            if (localizacionId.HasValue)
                ventas = ventas.Where(v => v.LocalizacionId == localizacionId.Value).ToList();
            var movimientos = await uow.Finanzas.ObtenerEnRangoAsync(desde, hasta, ct);

            return new ResumenFinanzas
            {
                Periodo = periodo,
                Desde = desde,
                Hasta = hasta,
                TotalVentas = ventas.Sum(v => v.Total),
                TotalIngresosExtra = movimientos.Where(m => m.Tipo == TipoMovimiento.Ingreso).Sum(m => m.Monto),
                TotalGastos = movimientos.Where(m => m.Tipo == TipoMovimiento.Gasto).Sum(m => m.Monto)
            };
        }
    }
}
