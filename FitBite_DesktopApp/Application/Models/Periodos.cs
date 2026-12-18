using FitBite_DesktopApp.Application.Exceptions;

namespace FitBite_DesktopApp.Application.Models
{
    // Calcula el rango de fechas que abarca cada periodo de reporte.
    // La semana va de lunes a domingo; si no se da fecha de referencia se usa hoy.
    public static class Periodos
    {
        public static (DateOnly Desde, DateOnly Hasta) ObtenerRango(PeriodoResumen periodo, DateOnly? referencia = null)
        {
            var fecha = referencia ?? DateOnly.FromDateTime(DateTime.Now);

            switch (periodo)
            {
                case PeriodoResumen.Diario:
                    return (fecha, fecha);

                case PeriodoResumen.Semanal:
                {
                    int diasDesdeLunes = ((int)fecha.DayOfWeek + 6) % 7;
                    var lunes = fecha.AddDays(-diasDesdeLunes);
                    return (lunes, lunes.AddDays(6));
                }

                case PeriodoResumen.Mensual:
                    return (
                        new DateOnly(fecha.Year, fecha.Month, 1),
                        new DateOnly(fecha.Year, fecha.Month, DateTime.DaysInMonth(fecha.Year, fecha.Month)));

                case PeriodoResumen.Anual:
                    return (new DateOnly(fecha.Year, 1, 1), new DateOnly(fecha.Year, 12, 31));

                default:
                    throw new ReglaNegocioException("El periodo seleccionado no es valido.");
            }
        }
    }
}
