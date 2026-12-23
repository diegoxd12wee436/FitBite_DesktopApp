using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
            vm.Productos.PropertyChanged += Productos_PropertyChanged;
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
            _vm.Encargos.DialogoVisible || _vm.Encargos.FormularioVisible ||
            _vm.Productos.DialogoVisible || _vm.Productos.FormularioVisible || _vm.Productos.CategoriasVisible;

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
                else if (_vm.Productos.DialogoVisible)
                {
                    _vm.Productos.CerrarDialogo();
                    e.Handled = true;
                }
                else if (_vm.Encargos.FormularioVisible)
                {
                    _vm.Encargos.CerrarFormularioCommand.Execute(null);
                    e.Handled = true;
                }
                else if (_vm.Productos.FormularioVisible)
                {
                    _vm.Productos.CerrarFormularioCommand.Execute(null);
                    e.Handled = true;
                }
                else if (_vm.Productos.CategoriasVisible)
                {
                    _vm.Productos.CerrarCategoriasCommand.Execute(null);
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
                else if (_vm.EsModuloProductos && VistaProductos.LimpiarBusquedaConEsc())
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

        private void Productos_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ProductosViewModel.FormularioVisible))
            {
                if (_vm.Productos.FormularioVisible)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        CampoProductoNombre.Focus();
                        CampoProductoNombre.SelectAll();
                        Keyboard.Focus(CampoProductoNombre);
                    }));
                }
                else if (!_vm.Productos.DialogoVisible && !_vm.Productos.CategoriasVisible && _vm.EsModuloProductos)
                {
                    VistaProductos.EnfocarBuscador();
                }
            }
            else if (e.PropertyName == nameof(ProductosViewModel.DialogoVisible))
            {
                if (_vm.Productos.DialogoVisible)
                {
                    // En confirmaciones se enfoca Cancelar para evitar acciones por accidente.
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        if (_vm.Productos.DialogoTieneSecundario)
                            BotonDialogoProductosCancelar.Focus();
                        else
                            BotonDialogoProductosAceptar.Focus();
                    }));
                }
                else if (!_vm.Productos.FormularioVisible && !_vm.Productos.CategoriasVisible && _vm.EsModuloProductos)
                {
                    VistaProductos.EnfocarBuscador();
                }
            }
            else if (e.PropertyName == nameof(ProductosViewModel.CategoriasVisible))
            {
                if (_vm.Productos.CategoriasVisible)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        CampoNuevaCategoria.Focus();
                        CampoNuevaCategoria.SelectAll();
                        Keyboard.Focus(CampoNuevaCategoria);
                    }));
                }
                else if (!_vm.Productos.DialogoVisible && !_vm.Productos.FormularioVisible && _vm.EsModuloProductos)
                {
                    VistaProductos.EnfocarBotonCategorias();
                }
            }
        }

        // Al pulsar Renombrar se activa la edicion inline y se enfoca el campo de esa fila.
        private void RenombrarCategoria_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement boton || boton.DataContext is not CategoriaGestionViewModel item)
                return;

            _vm.Productos.IniciarRenombrarCategoriaCommand.Execute(item);

            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                DependencyObject? contenedor = boton;
                while (contenedor != null && contenedor is not ContentPresenter)
                    contenedor = VisualTreeHelper.GetParent(contenedor);

                TextBox? campo = BuscarDescendiente<TextBox>(contenedor ?? boton, "NombreCategoriaEditable");
                if (campo is null || !ReferenceEquals(campo.DataContext, item))
                    return;

                campo.Focus();
                campo.SelectAll();
                Keyboard.Focus(campo);
            }));
        }

        // Enter guarda el nombre; el resto de teclas sigue escribiendo normal.
        private void NombreCategoriaEditable_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            if (sender is FrameworkElement { DataContext: CategoriaGestionViewModel item }
                && _vm.Productos.GuardarNombreCategoriaCommand.CanExecute(item))
            {
                _vm.Productos.GuardarNombreCategoriaCommand.Execute(item);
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
