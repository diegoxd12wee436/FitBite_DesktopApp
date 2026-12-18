namespace FitBite_DesktopApp.Application.Models
{
    // Periodos que el usuario puede pedir en los reportes de finanzas.
    public enum PeriodoResumen
    {
        Diario,
        Semanal,
        Mensual,
        Anual
    }

    // Resultado calculado de finanzas para un rango de fechas. No se guarda en la BD.
    // Ingresos = ventas no anuladas + ingresos extra manuales. Gastos = gastos manuales.
    public class ResumenFinanzas
    {
        public PeriodoResumen Periodo { get; set; }
        public DateOnly Desde { get; set; }
        public DateOnly Hasta { get; set; }

        public decimal TotalVentas { get; set; }
        public decimal TotalIngresosExtra { get; set; }
        public decimal TotalGastos { get; set; }

        public decimal TotalIngresos => TotalVentas + TotalIngresosExtra;
        public decimal Balance => TotalIngresos - TotalGastos;
    }
}
