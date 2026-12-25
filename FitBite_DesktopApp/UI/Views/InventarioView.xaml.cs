using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco; la logica vive en InventarioViewModel.
    public partial class InventarioView : UserControl
    {
        public InventarioView()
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

        public void EnfocarBotonRegistrar()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonRegistrarMovimiento.Focus();
                Keyboard.Focus(BotonRegistrarMovimiento);
            }));
        }

        // Esc limpia la busqueda cuando hay texto escrito.
        public bool LimpiarBusquedaConEsc()
        {
            if (DataContext is not ViewModels.InventarioViewModel vm || string.IsNullOrEmpty(vm.TextoBusqueda))
                return false;

            vm.TextoBusqueda = string.Empty;
            return true;
        }
    }
}
