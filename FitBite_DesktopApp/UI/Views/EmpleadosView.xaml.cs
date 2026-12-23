using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco; la logica vive en EmpleadosViewModel.
    public partial class EmpleadosView : UserControl
    {
        public EmpleadosView()
        {
            InitializeComponent();
        }

        public void EnfocarNuevoEmpleado()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonNuevoEmpleado.Focus();
                Keyboard.Focus(BotonNuevoEmpleado);
            }));
        }
    }
}
