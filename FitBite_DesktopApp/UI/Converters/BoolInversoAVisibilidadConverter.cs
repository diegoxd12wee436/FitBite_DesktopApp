using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FitBite_DesktopApp.UI.Converters
{
    // true -> Collapsed, false -> Visible. Util para mostrar estados vacios.
    public sealed class BoolInversoAVisibilidadConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true ? Visibility.Collapsed : Visibility.Visible;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            Binding.DoNothing;
    }
}
