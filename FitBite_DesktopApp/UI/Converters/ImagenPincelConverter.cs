using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FitBite_DesktopApp.UI.Converters
{
    // Convierte la foto de un producto en un pincel de imagen que respeta esquinas redondeadas.
    // Si no hay foto devuelve null y la interfaz muestra la inicial.
    public sealed class ImagenPincelConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not ImageSource imagen)
                return null;

            var pincel = new ImageBrush(imagen)
            {
                Stretch = Stretch.UniformToFill
            };
            pincel.Freeze();
            return pincel;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            Binding.DoNothing;
    }
}
