using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FitBite_DesktopApp.UI.Converters
{
    // Convierte una clave de icono (por ejemplo "search") en la geometria del recurso "Icono.search".
    public sealed class IconoConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string clave || string.IsNullOrWhiteSpace(clave))
                return null;

            string recurso = clave.StartsWith("Icono.", StringComparison.Ordinal) ? clave : $"Icono.{clave}";
            return System.Windows.Application.Current?.TryFindResource(recurso) as Geometry;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            Binding.DoNothing;
    }
}
