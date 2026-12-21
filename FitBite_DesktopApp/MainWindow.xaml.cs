using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp
{
    // Ventana principal: navegacion lateral, atajos y dialogos superpuestos.
    public partial class MainWindow : Window
    {
        private readonly ShellViewModel _vm;
        private bool _inicializado;

        public MainWindow(ShellViewModel vm)
        {
            InitializeComponent();

            // En pantallas pequeñas con escala (por ejemplo 1366x768 al 125 %)
            // la ventana no debe quedar mas grande que el area de trabajo.
            Rect area = SystemParameters.WorkArea;
            if (Width > area.Width)
                Width = area.Width;
            if (Height > area.Height)
                Height = area.Height;

            _vm = vm;
            DataContext = vm;
            vm.Pos.PropertyChanged += Pos_PropertyChanged;
            vm.Encargos.PropertyChanged += Encargos_PropertyChanged;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_inicializado)
                return;

            _inicializado = true;
            await _vm.InicializarAsync();

            if (_vm.EsModuloVender)
                VistaPos.EnfocarBuscador();
        }

        private bool HayOverlayAbierto =>
            _vm.Pos.DialogoVisible || _vm.Pos.VentasDiaVisible ||
            _vm.Encargos.DialogoVisible || _vm.Encargos.FormularioVisible;

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
            {
                if (HayOverlayAbierto)
                    return;

                if (!_vm.EsModuloVender)
                    _vm.VolverAVenderCommand.Execute(null);

                VistaPos.EnfocarBuscador();
                e.Handled = true;
            }
            else if (e.Key == Key.F8)
            {
                if (HayOverlayAbierto || !_vm.EsModuloVender)
                    return;

                if (_vm.Pos.CobrarCommand.CanExecute(null))
                    _vm.Pos.CobrarCommand.Execute(null);

                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                if (_vm.Pos.DialogoVisible)
                {
                    _vm.Pos.CerrarDialogo();
                    e.Handled = true;
                }
                else if (_vm.Encargos.DialogoVisible)
                {
                    _vm.Encargos.CerrarDialogo();
                    e.Handled = true;
                }
                else if (_vm.Encargos.FormularioVisible)
                {
                    _vm.Encargos.CerrarFormularioCommand.Execute(null);
                    e.Handled = true;
                }
                else if (_vm.Pos.VentasDiaVisible)
                {
                    _vm.Pos.CerrarVentasDiaCommand.Execute(null);
                    e.Handled = true;
                }
                else if (_vm.EsModuloVender && VistaPos.LimpiarBusquedaConEsc())
                {
                    e.Handled = true;
                }
            }
        }

        private void Pos_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PosViewModel.DialogoVisible))
            {
                if (_vm.Pos.DialogoVisible)
                {
                    // En confirmaciones se enfoca Cancelar para evitar anular por accidente.
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        if (_vm.Pos.DialogoTieneSecundario)
                            BotonDialogoCancelar.Focus();
                        else
                            BotonDialogoAceptar.Focus();
                    }));
                }
                else if (!_vm.Pos.VentasDiaVisible && _vm.EsModuloVender)
                {
                    VistaPos.EnfocarBuscador();
                }
            }
            else if (e.PropertyName == nameof(PosViewModel.VentasDiaVisible))
            {
                if (_vm.Pos.VentasDiaVisible)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Input,
                        new Action(() => BotonCerrarVentas.Focus()));
                }
                else if (!_vm.Pos.DialogoVisible && _vm.EsModuloVender)
                {
                    VistaPos.EnfocarBuscador();
                }
            }
        }

        private void Encargos_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EncargosViewModel.FormularioVisible))
            {
                if (_vm.Encargos.FormularioVisible)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        CampoFormularioCliente.Focus();
                        CampoFormularioCliente.SelectAll();
                        Keyboard.Focus(CampoFormularioCliente);
                    }));
                }
                else if (!_vm.Encargos.DialogoVisible && _vm.EsModuloEncargos)
                {
                    VistaEncargos.EnfocarNuevoEncargo();
                }
            }
            else if (e.PropertyName == nameof(EncargosViewModel.DialogoVisible))
            {
                if (_vm.Encargos.DialogoVisible)
                {
                    // En confirmaciones se enfoca Cancelar para evitar acciones por accidente.
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        if (_vm.Encargos.DialogoTieneSecundario)
                            BotonDialogoEncargosCancelar.Focus();
                        else
                            BotonDialogoEncargosAceptar.Focus();
                    }));
                }
                else if (!_vm.Encargos.FormularioVisible && _vm.EsModuloEncargos)
                {
                    VistaEncargos.EnfocarNuevoEncargo();
                }
            }
        }
    }
}
