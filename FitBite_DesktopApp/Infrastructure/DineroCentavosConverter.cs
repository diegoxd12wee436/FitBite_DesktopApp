using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FitBite_DesktopApp.Infrastructure
{
    // El dominio trabaja el dinero como decimal (ej: 25.50).
    // En SQLite se guarda como long en centavos (ej: 2550) para no perder precision
    // ni tener errores de redondeo como pasaba con double.
    public class DineroCentavosConverter : ValueConverter<decimal, long>
    {
        public DineroCentavosConverter()
            : base(
                dinero => (long)Math.Round(dinero * 100m, MidpointRounding.AwayFromZero),
                centavos => centavos / 100m)
        {
        }
    }
}
