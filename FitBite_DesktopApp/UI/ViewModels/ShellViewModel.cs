using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Ventana principal: barra lateral de modulos y el modulo activo.
    public sealed class ShellViewModel : ObservableObject
    {
        private ModuloNavegacionViewModel _moduloActivo;

        public ShellViewModel(
            PosViewModel pos,
            EncargosViewModel encargos,
            ProductosViewModel productos,
            InventarioViewModel inventario,
            FinanzasViewModel finanzas,
            EmpleadosViewModel empleados,
            AjustesViewModel ajustes,
            AyudaViewModel ayuda)
        {
            Pos = pos;
            Encargos = encargos;
            Productos = productos;
            Inventario = inventario;
            Finanzas = finanzas;
            Empleados = empleados;
            Ajustes = ajustes;
            Ayuda = ayuda;

            Pos.PropertyChanged += AlCambiarPos;
            Encargos.PropertyChanged += AlCambiarEncargos;
            Productos.PropertyChanged += AlCambiarProductos;
            Inventario.PropertyChanged += AlCambiarInventario;
            Finanzas.PropertyChanged += AlCambiarResumen;
            Empleados.PropertyChanged += AlCambiarResumen;
            Ajustes.PropertyChanged += AlCambiarResumen;
            Ayuda.PropertyChanged += AlCambiarResumen;
            Ajustes.ConfiguracionGuardada += AlGuardarConfiguracion;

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

            SeleccionarModuloCommand = new AsyncRelayCommand(p =>
            {
                if (p is ModuloNavegacionViewModel modulo)
                    return SeleccionarAsync(modulo);
                return Task.CompletedTask;
            });
            VolverAVenderCommand = new AsyncRelayCommand(_ => SeleccionarAsync(ModulosOperacion[0]));
        }

        public PosViewModel Pos { get; }
        public EncargosViewModel Encargos { get; }
        public ProductosViewModel Productos { get; }
        public InventarioViewModel Inventario { get; }
        public FinanzasViewModel Finanzas { get; }
        public EmpleadosViewModel Empleados { get; }
        public AjustesViewModel Ajustes { get; }
        public AyudaViewModel Ayuda { get; }

        public ObservableCollection<ModuloNavegacionViewModel> ModulosOperacion { get; } = new();
        public ObservableCollection<ModuloNavegacionViewModel> ModulosSistema { get; } = new();
        public ICommand SeleccionarModuloCommand { get; }
        public ICommand VolverAVenderCommand { get; }

        public bool EsModuloVender => _moduloActivo.Clave == "vender";
        public bool EsModuloEncargos => _moduloActivo.Clave == "encargos";
        public bool EsModuloProductos => _moduloActivo.Clave == "productos";
        public bool EsModuloInventario => _moduloActivo.Clave == "inventario";
        public bool EsModuloFinanzas => _moduloActivo.Clave == "finanzas";
        public bool EsModuloEmpleados => _moduloActivo.Clave == "empleados";
        public bool EsModuloAjustes => _moduloActivo.Clave == "ajustes";
        public bool EsModuloAyuda => _moduloActivo.Clave == "ayuda";
        public string ModuloActualTitulo => _moduloActivo.Titulo;
        public string ModuloActualDescripcion => _moduloActivo.Descripcion;
        public string ModuloActualIconoClave => _moduloActivo.IconoClave;

        // La barra de herramientas muestra "Punto de venta" para Vender y el nombre del modulo en el resto.
        public string TituloBarraHerramientas => EsModuloVender ? "Punto de venta" : ModuloActualTitulo;

        public string EstadoTexto
        {
            get
            {
                if (EsModuloVender)
                    return Pos.EstadoTexto;
                return "Listo";
            }
        }

        public string ResumenEstado
        {
            get
            {
                if (EsModuloVender)
                    return Pos.ResumenEstado;
                if (EsModuloEncargos)
                    return Encargos.ResumenEstado;
                if (EsModuloProductos)
                    return Productos.ResumenEstado;
                if (EsModuloInventario)
                    return Inventario.ResumenEstado;
                if (EsModuloFinanzas)
                    return Finanzas.ResumenEstado;
                if (EsModuloEmpleados)
                    return Empleados.ResumenEstado;
                if (EsModuloAjustes)
                    return Ajustes.ResumenEstado;
                if (EsModuloAyuda)
                    return Ayuda.ResumenEstado;
                return string.Empty;
            }
        }

        public async Task InicializarAsync()
        {
            await Pos.InicializarAsync();
            await Encargos.InicializarAsync();
            await Inventario.RefrescarAsync();
            ActualizarBadgeEncargos();
            ActualizarBadgeInventario();
        }

        private async Task SeleccionarAsync(ModuloNavegacionViewModel modulo)
        {
            if (ReferenceEquals(_moduloActivo, modulo))
                return;

            _moduloActivo.FijarActivo(false);
            _moduloActivo = modulo;
            _moduloActivo.FijarActivo(true);

            Avisar(nameof(EsModuloVender));
            Avisar(nameof(EsModuloEncargos));
            Avisar(nameof(EsModuloProductos));
            Avisar(nameof(EsModuloInventario));
            Avisar(nameof(EsModuloFinanzas));
            Avisar(nameof(EsModuloEmpleados));
            Avisar(nameof(EsModuloAjustes));
            Avisar(nameof(EsModuloAyuda));
            Avisar(nameof(ModuloActualTitulo));
            Avisar(nameof(ModuloActualDescripcion));
            Avisar(nameof(ModuloActualIconoClave));
            Avisar(nameof(TituloBarraHerramientas));
            Avisar(nameof(EstadoTexto));
            Avisar(nameof(ResumenEstado));

            if (EsModuloEncargos)
                await Encargos.RefrescarAsync();
            else if (EsModuloProductos)
                await Productos.RefrescarAsync();
            else if (EsModuloInventario)
                await Inventario.RefrescarAsync();
            else if (EsModuloFinanzas)
                await Finanzas.RefrescarAsync();
            else if (EsModuloEmpleados)
                await Empleados.RefrescarAsync();
            else if (EsModuloAjustes)
                await Ajustes.RefrescarAsync();
            else if (EsModuloAyuda)
                await Ayuda.RefrescarAsync();
            else if (EsModuloVender)
                await Pos.RefrescarCatalogoAsync();
        }

        private async void AlGuardarConfiguracion(object? sender, EventArgs e)
        {
            await Pos.RefrescarConfiguracionAsync();
        }

        private void AlCambiarPos(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PosViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
            else if (e.PropertyName == nameof(PosViewModel.EstadoTexto) && EsModuloVender)
                Avisar(nameof(EstadoTexto));
        }

        private void AlCambiarEncargos(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EncargosViewModel.Pendientes))
                ActualizarBadgeEncargos();
            else if (e.PropertyName == nameof(EncargosViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
        }

        private void AlCambiarProductos(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ProductosViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
        }

        private void AlCambiarInventario(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(InventarioViewModel.AlertasStock))
                ActualizarBadgeInventario();
            else if (e.PropertyName == nameof(InventarioViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
        }

        private void AlCambiarResumen(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FinanzasViewModel.ResumenEstado)
                || e.PropertyName == nameof(EmpleadosViewModel.ResumenEstado)
                || e.PropertyName == nameof(AjustesViewModel.ResumenEstado)
                || e.PropertyName == nameof(AyudaViewModel.ResumenEstado))
                Avisar(nameof(ResumenEstado));
        }

        private void ActualizarBadgeEncargos()
        {
            var encargos = ModulosOperacion.FirstOrDefault(m => m.Clave == "encargos");
            encargos?.FijarBadge(Encargos.Pendientes > 0 ? Encargos.Pendientes.ToString() : string.Empty);
        }

        private void ActualizarBadgeInventario()
        {
            var inventario = ModulosOperacion.FirstOrDefault(m => m.Clave == "inventario");
            inventario?.FijarBadge(Inventario.AlertasStock > 0 ? Inventario.AlertasStock.ToString() : string.Empty);
        }
    }
}
