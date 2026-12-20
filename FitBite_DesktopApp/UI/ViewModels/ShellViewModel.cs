using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Ventana principal: barra lateral de modulos y el modulo Vender activo.
    public sealed class ShellViewModel : ObservableObject
    {
        private ModuloNavegacionViewModel _moduloActivo;

        public ShellViewModel(PosViewModel pos)
        {
            Pos = pos;
            Pos.PropertyChanged += AlCambiarPos;

            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "vender", "Vender", "shopping-bag", "Cobra productos del catálogo y calcula el cambio."));
            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "encargos", "Encargos", "clipboard-list", "Pedidos especiales fuera del catálogo, sin descontar stock."));
            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "productos", "Productos", "package", "Catálogo, precios, costos y disponibilidad."));
            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "inventario", "Inventario", "boxes", "Entradas, salidas, ajustes e historial de stock."));
            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "finanzas", "Finanzas", "chart-no-axes-column", "Ventas, gastos, ingresos y balance del negocio."));
            ModulosOperacion.Add(new ModuloNavegacionViewModel(
                "empleados", "Empleados", "users", "Personal, asistencias y pagos."));

            ModulosSistema.Add(new ModuloNavegacionViewModel(
                "ajustes", "Ajustes", "settings", "Nombre del negocio, moneda, métodos de pago y respaldos."));
            ModulosSistema.Add(new ModuloNavegacionViewModel(
                "ayuda", "Ayuda", "circle-help", "Guía rápida y atajos de teclado del punto de venta."));

            _moduloActivo = ModulosOperacion[0];
            _moduloActivo.FijarActivo(true);

            SeleccionarModuloCommand = new RelayCommand(p =>
            {
                if (p is ModuloNavegacionViewModel modulo)
                    Seleccionar(modulo);
            });
            VolverAVenderCommand = new RelayCommand(_ => Seleccionar(ModulosOperacion[0]));
        }

        public PosViewModel Pos { get; }
        public ObservableCollection<ModuloNavegacionViewModel> ModulosOperacion { get; } = new();
        public ObservableCollection<ModuloNavegacionViewModel> ModulosSistema { get; } = new();
        public ICommand SeleccionarModuloCommand { get; }
        public ICommand VolverAVenderCommand { get; }

        public bool EsModuloVender => _moduloActivo.Clave == "vender";
        public bool EsModuloPlaceholder => !EsModuloVender;
        public string ModuloActualTitulo => _moduloActivo.Titulo;
        public string ModuloActualDescripcion => _moduloActivo.Descripcion;
        public string ModuloActualIconoClave => _moduloActivo.IconoClave;
        public string ResumenEstado => EsModuloVender ? Pos.ResumenEstado : "Módulo en preparación";

        public async Task InicializarAsync()
        {
            await Pos.InicializarAsync();
            ActualizarBadgeEncargos();
        }

        private void Seleccionar(ModuloNavegacionViewModel modulo)
        {
            if (ReferenceEquals(_moduloActivo, modulo))
                return;

            _moduloActivo.FijarActivo(false);
            _moduloActivo = modulo;
            _moduloActivo.FijarActivo(true);

            Avisar(nameof(EsModuloVender));
            Avisar(nameof(EsModuloPlaceholder));
            Avisar(nameof(ModuloActualTitulo));
            Avisar(nameof(ModuloActualDescripcion));
            Avisar(nameof(ModuloActualIconoClave));
            Avisar(nameof(ResumenEstado));
        }

        private void AlCambiarPos(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PosViewModel.EncargosPendientes))
                ActualizarBadgeEncargos();
            else if (e.PropertyName == nameof(PosViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
        }

        private void ActualizarBadgeEncargos()
        {
            var encargos = ModulosOperacion.FirstOrDefault(m => m.Clave == "encargos");
            encargos?.FijarBadge(Pos.EncargosPendientes > 0 ? Pos.EncargosPendientes.ToString() : string.Empty);
        }
    }
}
