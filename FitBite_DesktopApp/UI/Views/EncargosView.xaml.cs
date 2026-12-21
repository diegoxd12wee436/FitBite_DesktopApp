using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco; la logica vive en EncargosViewModel.
    public partial class EncargosView : UserControl
    {
        public EncargosView()
        {
            InitializeComponent();
        }

        public void EnfocarNuevoEncargo()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonNuevoEncargo.Focus();
                Keyboard.Focus(BotonNuevoEncargo);
            }));
        }
    }
}
