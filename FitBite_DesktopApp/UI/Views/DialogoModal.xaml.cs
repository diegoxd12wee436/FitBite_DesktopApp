using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp.UI.Views
{
    // Solo mueve el foco al boton seguro cuando se abre el dialogo; la logica vive en DialogoViewModel.
    public partial class DialogoModal : UserControl
    {
        private DialogoViewModel? _vm;

        public DialogoModal()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => Enganchar(DataContext as DialogoViewModel);
            Loaded += (_, _) => Enganchar(DataContext as DialogoViewModel);
            Unloaded += (_, _) => Enganchar(null);
        }

        private void Enganchar(DialogoViewModel? nuevo)
        {
            if (ReferenceEquals(_vm, nuevo))
                return;

            if (_vm != null)
                _vm.PropertyChanged -= Dialogo_PropertyChanged;

            _vm = nuevo;

            if (_vm != null)
                _vm.PropertyChanged += Dialogo_PropertyChanged;
        }

        private void Dialogo_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(DialogoViewModel.Visible) || _vm is null || !_vm.Visible)
                return;

            var vm = _vm;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                Button objetivo;
                if (vm.EsConfirmacionPeligro)
                    objetivo = BotonCancelar;
                else if (vm.EsConfirmacionPrimaria)
                    objetivo = BotonConfirmarPrimario;
                else
                    objetivo = BotonAceptar;

                objetivo.Focus();
                Keyboard.Focus(objetivo);
            }));
        }
    }
}
