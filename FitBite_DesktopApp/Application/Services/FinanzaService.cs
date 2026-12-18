using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;

namespace FitBite_DesktopApp.Application.Services
{
    public class FinanzaService
    {
        public void AgregarMovimientoFinanza(Finanza movimiento)
        {
            // validaciones
            if (movimiento.Monto <= 0)
            {
                throw new ArgumentException("El monto no puede ser 0");
            }
            if (movimiento.Tipo == TipoMovimiento.Gasto && movimiento.CategoriaGasto == null)
            {
                throw new ArgumentException("Si es un gasto debe tener una categoria");
            }
            if (movimiento.Tipo == TipoMovimiento.Ingreso && movimiento.CategoriaGasto != null)
            {
                throw new ArgumentException("Si es un ingreso no debe tener una categoria");
            }

            using (var db = new FitBiteDBContext())
            {
                db.Finanzas.Add(movimiento);
                db.SaveChanges();
            }
        }

        public List<Finanza> VerMovimientosFinanzas(PeriodoResumen periodo)
        {
            using (var db = new FitBiteDBContext())
            {
                // TODO (Fase 3): filtrar por el rango de fechas segun el periodo.
                return db.Finanzas.ToList();
            }
        }
    }
}
