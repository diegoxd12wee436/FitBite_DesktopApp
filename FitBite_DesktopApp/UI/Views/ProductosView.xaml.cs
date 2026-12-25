using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco; la logica vive en ProductosViewModel.
    public partial class ProductosView : UserControl
    {
        public ProductosView()
        {
            InitializeComponent();
        }

        public void EnfocarBuscador()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                Buscador.Focus();
                Buscador.SelectAll();
                Keyboard.Focus(Buscador);
            }));
        }

        // Esc limpia la busqueda cuando hay texto escrito.
        public bool LimpiarBusquedaConEsc()
        {
            if (DataContext is not ProductosViewModel vm || string.IsNullOrEmpty(vm.TextoBusqueda))
                return false;

            vm.TextoBusqueda = string.Empty;
            return true;
        }

        // Devuelve el foco al boton que abre el panel de categorias al cerrarlo.
        public void EnfocarBotonCategorias()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonCategorias.Focus();
                Keyboard.Focus(BotonCategorias);
            }));
        }

        // Devuelve el foco al boton de actualizacion masiva al cerrar su panel.
        public void EnfocarBotonActualizarPrecios()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonActualizarPrecios.Focus();
                Keyboard.Focus(BotonActualizarPrecios);
            }));
        }
    }
}
