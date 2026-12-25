using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FitBite_DesktopApp.UI.Views
{
    // La vista solo mueve el foco; la logica vive en FinanzasViewModel.
    public partial class FinanzasView : UserControl
    {
        public FinanzasView()
        {
            InitializeComponent();
        }

        public void EnfocarNuevoMovimiento()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonNuevoMovimiento.Focus();
                Keyboard.Focus(BotonNuevoMovimiento);
            }));
        }

        public void EnfocarCategorias()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                BotonCategoriasFinanzas.Focus();
                Keyboard.Focus(BotonCategoriasFinanzas);
            }));
        }
    }
}
