using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco al renombrar un metodo; la logica vive en AjustesViewModel.
    public partial class AjustesView : UserControl
    {
        public AjustesView()
        {
            InitializeComponent();
        }

        private void RenombrarMetodo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement boton || boton.DataContext is not MetodoPagoGestionViewModel item)
                return;

            if (DataContext is AjustesViewModel vm)
                vm.IniciarRenombrarMetodoCommand.Execute(item);

            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                DependencyObject? contenedor = boton;
                while (contenedor != null && contenedor is not ContentPresenter)
                    contenedor = VisualTreeHelper.GetParent(contenedor);

                TextBox? campo = BuscarDescendiente<TextBox>(contenedor ?? boton, "NombreMetodoEditable");
                if (campo is null || !ReferenceEquals(campo.DataContext, item))
                    return;

                campo.Focus();
                campo.SelectAll();
                Keyboard.Focus(campo);
            }));
        }

        private void NombreMetodoEditable_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            if (sender is FrameworkElement { DataContext: MetodoPagoGestionViewModel item }
                && DataContext is AjustesViewModel vm
                && vm.GuardarNombreMetodoCommand.CanExecute(item))
            {
                vm.GuardarNombreMetodoCommand.Execute(item);
            }
        }

        private void RenombrarLocalizacion_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement boton || boton.DataContext is not LocalizacionGestionViewModel item)
                return;

            if (DataContext is AjustesViewModel vm)
                vm.IniciarRenombrarLocalizacionCommand.Execute(item);

            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                DependencyObject? contenedor = boton;
                while (contenedor != null && contenedor is not ContentPresenter)
                    contenedor = VisualTreeHelper.GetParent(contenedor);

                TextBox? campo = BuscarDescendiente<TextBox>(contenedor ?? boton, "NombreLocalizacionEditable");
                if (campo is null || !ReferenceEquals(campo.DataContext, item))
                    return;

                campo.Focus();
                campo.SelectAll();
                Keyboard.Focus(campo);
            }));
        }

        private void NombreLocalizacionEditable_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            if (sender is FrameworkElement { DataContext: LocalizacionGestionViewModel item }
                && DataContext is AjustesViewModel vm
                && vm.GuardarNombreLocalizacionCommand.CanExecute(item))
            {
                vm.GuardarNombreLocalizacionCommand.Execute(item);
            }
        }

        private static T? BuscarDescendiente<T>(DependencyObject raiz, string nombre) where T : FrameworkElement
        {
            int hijos = VisualTreeHelper.GetChildrenCount(raiz);
            for (int i = 0; i < hijos; i++)
            {
                DependencyObject hijo = VisualTreeHelper.GetChild(raiz, i);
                if (hijo is T encontrado && encontrado.Name == nombre)
                    return encontrado;

                T? resultado = BuscarDescendiente<T>(hijo, nombre);
                if (resultado is not null)
                    return resultado;
            }
            return null;
        }
    }
}
