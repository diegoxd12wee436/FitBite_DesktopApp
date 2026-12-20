using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo se encarga del foco del buscador; la logica vive en PosViewModel.
    public partial class PosView : UserControl
    {
        public PosView()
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
            if (DataContext is not PosViewModel vm || string.IsNullOrEmpty(vm.TextoBusqueda))
                return false;

            vm.TextoBusqueda = string.Empty;
            return true;
        }
    }
}
