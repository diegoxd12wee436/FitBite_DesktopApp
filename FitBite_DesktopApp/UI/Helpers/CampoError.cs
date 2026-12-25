using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FitBite_DesktopApp.UI.Helpers
{
    // Propiedad adjunta para marcar un campo con error y llevarle el foco al fallar la validacion.
    public static class CampoError
    {
        public static readonly DependencyProperty ActivoProperty =
            DependencyProperty.RegisterAttached(
                "Activo",
                typeof(bool),
                typeof(CampoError),
                new PropertyMetadata(false, AlCambiarActivo));

        public static void SetActivo(DependencyObject elemento, bool valor) =>
            elemento.SetValue(ActivoProperty, valor);

        public static bool GetActivo(DependencyObject elemento) =>
            (bool)elemento.GetValue(ActivoProperty);

        private static void AlCambiarActivo(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is not true || elemento is not FrameworkElement campo || !campo.IsLoaded || !campo.IsVisible)
                return;

            campo.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                campo.Focus();
                if (campo is TextBox texto)
                    texto.SelectAll();
                Keyboard.Focus(campo);
            }));
        }
    }
}
