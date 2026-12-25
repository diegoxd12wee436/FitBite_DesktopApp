using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    public enum TipoDialogo
    {
        Exito,
        Error,
        Confirmacion,
        ConfirmacionPrimaria
    }

    // Logica de la pantalla Vender: catalogo, ticket, cobro en efectivo y ventas del dia.
    public sealed class PosViewModel : ObservableObject
    {
        private readonly ProductoService _productoService;
        private readonly LocalizacionService _localizacionService;
        private readonly VentaService _ventaService;
        private readonly MetodoPagoService _metodoPagoService;
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly DispatcherTimer _reloj;

        private readonly List<ProductoVentaViewModel> _todosLosProductos = new();
        private readonly Dictionary<int, ProductoVentaViewModel> _productosPorId = new();
        private readonly List<Venta> _ventasHoy = new();

        private string _simboloMoneda = "$";
        private bool _inicializado;

        private OpcionComboViewModel? _localizacionSeleccionada;
        private int? _localizacionIdCargada;
        private bool _cargandoLocalizacion;
        private int _versionCatalogo;

        private string _textoBusqueda = string.Empty;
        private CategoriaFiltroViewModel? _categoriaSeleccionada;
        private MetodoPagoOpcionViewModel? _metodoSeleccionado;

        private decimal _total;
        private string _recibidoTexto = string.Empty;
        private decimal _cambio;
        private bool _cambioEsFaltante;
        private bool _cobrando;

        private bool _dialogoVisible;
        private TipoDialogo _dialogoTipo;
        private string _dialogoTitulo = string.Empty;
        private string _dialogoMensaje = string.Empty;
        private string _dialogoDetalle = string.Empty;
        private string _dialogoTextoPrimario = "Entendido";
        private Func<Task>? _dialogoAccionPrimaria;

        private bool _ventasDiaVisible;

        private string _estadoTexto = "Cargando...";
        private string _fechaHoraTexto = string.Empty;
        private int _ventasHoyCantidad;
        private decimal _ventasHoyTotal;

        public PosViewModel(
            ProductoService productoService,
            LocalizacionService localizacionService,
            VentaService ventaService,
            MetodoPagoService metodoPagoService,
            ConfiguracionNegocioService configuracionService)
        {
            _productoService = productoService;
            _localizacionService = localizacionService;
            _ventaService = ventaService;
            _metodoPagoService = metodoPagoService;
            _configuracionService = configuracionService;

            AgregarProductoCommand = new RelayCommand(p => { if (p is ProductoVentaViewModel producto) AgregarProducto(producto); });
            QuitarProductoCommand = new RelayCommand(p => { if (p is ProductoVentaViewModel producto) QuitarProducto(producto); });
            AumentarLineaCommand = new RelayCommand(p => { if (p is LineaTicketViewModel linea) AumentarLinea(linea); });
            DisminuirLineaCommand = new RelayCommand(p => { if (p is LineaTicketViewModel linea) DisminuirLinea(linea); });
            QuitarLineaCommand = new RelayCommand(p => { if (p is LineaTicketViewModel linea) QuitarLinea(linea); });
            LimpiarTicketCommand = new RelayCommand(_ => LimpiarTicket(), _ => TieneLineas);
            SeleccionarCategoriaCommand = new RelayCommand(p => { if (p is CategoriaFiltroViewModel categoria) SeleccionarCategoria(categoria); });
            SeleccionarMetodoPagoCommand = new RelayCommand(p => { if (p is MetodoPagoOpcionViewModel metodo) SeleccionarMetodoPago(metodo); });
            AplicarMontoRapidoCommand = new RelayCommand(p => { if (p is MontoRapidoViewModel monto) AplicarMontoRapido(monto); });
            LimpiarBusquedaCommand = new RelayCommand(_ => TextoBusqueda = string.Empty);
            AgregarPrimerResultadoCommand = new RelayCommand(_ => AgregarPrimerResultado());
            QuitarFiltrosCommand = new RelayCommand(_ => QuitarFiltros(), _ => FiltroActivo);
            AbrirVentasDiaCommand = new AsyncRelayCommand(_ => AbrirVentasDiaAsync());
            CerrarVentasDiaCommand = new RelayCommand(_ => VentasDiaVisible = false);
            PedirAnulacionCommand = new RelayCommand(p => { if (p is VentaDiaViewModel venta) PedirAnulacion(venta); });
            CobrarCommand = new AsyncRelayCommand(_ => CobrarAsync(), _ => PuedeCobrar);
            DialogoPrimarioCommand = new AsyncRelayCommand(_ => EjecutarDialogoPrimarioAsync());
            DialogoSecundarioCommand = new RelayCommand(_ => CerrarDialogo());

            _fechaHoraTexto = Formato.FechaHora(DateTime.Now);
            _reloj = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(20)
            };
            _reloj.Tick += (_, _) => FijarFechaHora(Formato.FechaHora(DateTime.Now));
            _reloj.Start();
        }

        public ObservableCollection<ProductoVentaViewModel> ProductosVisibles { get; } = new();
        public ObservableCollection<CategoriaFiltroViewModel> Categorias { get; } = new();
        public ObservableCollection<LineaTicketViewModel> Lineas { get; } = new();
        public ObservableCollection<MetodoPagoOpcionViewModel> MetodosPago { get; } = new();
        public ObservableCollection<MontoRapidoViewModel> MontosRapidos { get; } = new();
        public ObservableCollection<VentaDiaViewModel> VentasDia { get; } = new();
        public ObservableCollection<OpcionComboViewModel> Localizaciones { get; } = new();

        public RelayCommand AgregarProductoCommand { get; }
        public RelayCommand QuitarProductoCommand { get; }
        public RelayCommand AumentarLineaCommand { get; }
        public RelayCommand DisminuirLineaCommand { get; }
        public RelayCommand QuitarLineaCommand { get; }
        public RelayCommand LimpiarTicketCommand { get; }
        public RelayCommand SeleccionarCategoriaCommand { get; }
        public RelayCommand SeleccionarMetodoPagoCommand { get; }
        public RelayCommand AplicarMontoRapidoCommand { get; }
        public RelayCommand LimpiarBusquedaCommand { get; }
        public RelayCommand AgregarPrimerResultadoCommand { get; }
        public RelayCommand QuitarFiltrosCommand { get; }
        public AsyncRelayCommand AbrirVentasDiaCommand { get; }
        public RelayCommand CerrarVentasDiaCommand { get; }
        public RelayCommand PedirAnulacionCommand { get; }
        public AsyncRelayCommand CobrarCommand { get; }
        public AsyncRelayCommand DialogoPrimarioCommand { get; }
        public RelayCommand DialogoSecundarioCommand { get; }

        public string SimboloMoneda => _simboloMoneda;
        public string FechaHoraTexto => _fechaHoraTexto;
        public string EstadoTexto => _estadoTexto;
        public string VentasHoyTotalTexto => Formato.Moneda(_ventasHoyTotal, _simboloMoneda);

        // Localizacion en la que se esta vendiendo: define precios y disponibilidad del catalogo.
        public OpcionComboViewModel? LocalizacionSeleccionada
        {
            get => _localizacionSeleccionada;
            set
            {
                if (ReferenceEquals(_localizacionSeleccionada, value)
                    || (value != null && _localizacionSeleccionada?.Id == value.Id))
                    return;

                _localizacionSeleccionada = value;
                Avisar(nameof(LocalizacionSeleccionada));
                Avisar(nameof(TieneLocalizacionSeleccionada));
                Avisar(nameof(LocalizacionActualTexto));

                if (_inicializado && value != null && !_cargandoLocalizacion)
                    _ = CambiarLocalizacionAsync();
            }
        }

        public bool TieneLocalizacionSeleccionada => _localizacionSeleccionada != null;
        public string LocalizacionActualTexto => _localizacionSeleccionada != null
            ? $"Vendiendo en {_localizacionSeleccionada.Nombre}"
            : "Selecciona una localización";

        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set
            {
                string nuevo = value ?? string.Empty;
                if (!PonSiCambia(ref _textoBusqueda, nuevo))
                    return;

                Avisar(nameof(MostrarPlaceholderBusqueda));
                AplicarFiltro();
            }
        }

        public bool MostrarPlaceholderBusqueda => string.IsNullOrEmpty(_textoBusqueda);

        public bool FiltroActivo =>
            (_categoriaSeleccionada?.Id ?? 0) != 0 || !string.IsNullOrWhiteSpace(_textoBusqueda);

        public string CantidadProductosVisiblesTexto
        {
            get
            {
                int visibles = ProductosVisibles.Count;
                int total = _todosLosProductos.Count;
                if (FiltroActivo)
                    return $"{visibles} de {total} productos";
                return total == 1 ? "1 producto" : $"{total} productos";
            }
        }

        public bool CatalogoVacio => _todosLosProductos.Count == 0;
        public bool SinResultados => _todosLosProductos.Count > 0 && ProductosVisibles.Count == 0;
        public bool ConProductosVisibles => ProductosVisibles.Count > 0;

        public decimal Total => _total;
        public string TotalTexto => Formato.Moneda(_total, _simboloMoneda);
        public bool TieneLineas => Lineas.Count > 0;
        public bool TicketVacio => Lineas.Count == 0;

        public string ResumenTicket
        {
            get
            {
                if (Lineas.Count == 0)
                    return "Venta nueva · 0 productos";
                return Lineas.Count == 1
                    ? "Venta nueva · 1 producto"
                    : $"Venta nueva · {Lineas.Count} productos";
            }
        }

        public string TextoBotonCobrar => TieneLineas ? $"Cobrar {TotalTexto}" : "Cobrar";

        public string ResumenEstado
        {
            get
            {
                string catalogo = _todosLosProductos.Count == 1
                    ? "1 producto"
                    : $"{_todosLosProductos.Count} productos";
                return TieneLineas
                    ? $"{catalogo} · {Lineas.Count} en el ticket"
                    : $"{catalogo} · ticket vacío";
            }
        }

        public string ResumenHoyTitulo
        {
            get
            {
                if (_ventasHoyCantidad == 0)
                    return "Sin ventas aún";
                return _ventasHoyCantidad == 1 ? "1 venta hoy" : $"{_ventasHoyCantidad} ventas hoy";
            }
        }

        public string ResumenHoyDetalle => _ventasHoyCantidad == 0
            ? "Al cobrar aparecerán aquí"
            : $"{Formato.Moneda(_ventasHoyTotal, _simboloMoneda)} vendidos";

        public string VentasDiaResumen
        {
            get
            {
                string ventas = _ventasHoyCantidad == 1 ? "1 venta" : $"{_ventasHoyCantidad} ventas";
                return $"{Formato.FechaCorta(DateTime.Now)} · {ventas} · {VentasHoyTotalTexto}";
            }
        }

        public bool VentasDiaVacio => _ventasHoyCantidad == 0;

        public bool VentasDiaVisible
        {
            get => _ventasDiaVisible;
            private set => PonSiCambia(ref _ventasDiaVisible, value);
        }

        public bool EsPagoEfectivo => _metodoSeleccionado?.EsEfectivo ?? false;
        public bool MostrarSeccionEfectivo => EsPagoEfectivo && TieneLineas;

        public string RecibidoTexto
        {
            get => _recibidoTexto;
            set
            {
                string original = value ?? string.Empty;
                string limpio = Formato.LimpiarNumero(original);

                if (_recibidoTexto != limpio)
                {
                    _recibidoTexto = limpio;
                    Avisar(nameof(RecibidoTexto));
                    Avisar(nameof(MostrarPlaceholderRecibido));
                    ActualizarPago();
                }
                else if (original != limpio)
                {
                    // Corrige en pantalla caracteres que no son numeros.
                    Avisar(nameof(RecibidoTexto));
                }
            }
        }

        public bool MostrarPlaceholderRecibido => string.IsNullOrEmpty(_recibidoTexto);
        public bool CambioEsFaltante => _cambioEsFaltante;

        public string CambioTexto
        {
            get
            {
                if (!TieneLineas || !EsPagoEfectivo)
                    return string.Empty;

                return _cambioEsFaltante
                    ? $"Faltan {Formato.Moneda(_cambio, _simboloMoneda)}"
                    : Formato.Moneda(_cambio, _simboloMoneda);
            }
        }

        public bool PuedeCobrar => TieneLineas
            && !_cobrando
            && _metodoSeleccionado != null
            && (!EsPagoEfectivo || !_cambioEsFaltante);

        public bool DialogoVisible => _dialogoVisible;
        public TipoDialogo DialogoTipo => _dialogoTipo;
        public string DialogoTitulo => _dialogoTitulo;
        public string DialogoMensaje => _dialogoMensaje;
        public string DialogoDetalle => _dialogoDetalle;
        public bool DialogoTieneDetalle => !string.IsNullOrWhiteSpace(_dialogoDetalle);
        public string DialogoTextoPrimario => _dialogoTextoPrimario;
        public bool DialogoTieneSecundario => _dialogoTipo == TipoDialogo.Confirmacion;

        public string DialogoIconoClave => _dialogoTipo switch
        {
            TipoDialogo.Exito => "circle-check",
            TipoDialogo.Error => "circle-alert",
            _ => "circle-help"
        };

        public async Task InicializarAsync()
        {
            if (_inicializado)
                return;

            try
            {
                var configuracion = await _configuracionService.ObtenerAsync();
                _simboloMoneda = string.IsNullOrWhiteSpace(configuracion.Moneda)
                    ? "$"
                    : configuracion.Moneda.Trim();

                Avisar(nameof(SimboloMoneda));

                await CargarLocalizacionesAsync();
                await RecargarCatalogoAsync();
                await CargarMetodosPagoAsync();
                await RecargarVentasHoyAsync();

                _inicializado = true;
                FijarEstado("Listo");
            }
            catch (Exception)
            {
                FijarEstado("Error al cargar");
                MostrarDialogoError(
                    "No se pudo cargar el punto de venta",
                    "Revisa la base de datos y vuelve a abrir la aplicación.",
                    string.Empty);
            }
        }

        // Se llama al volver a Vender para reflejar cambios hechos en Productos o Inventario.
        public async Task RefrescarCatalogoAsync()
        {
            if (!_inicializado)
            {
                await InicializarAsync();
                return;
            }

            try
            {
                await CargarLocalizacionesAsync();
                await RecargarCatalogoAsync();
            }
            catch
            {
                // Si falla, se conserva el catalogo que ya estaba cargado.
            }
        }

        // Se llama cuando Ajustes guarda el nombre del negocio, la moneda o los metodos de pago.
        public async Task RefrescarConfiguracionAsync()
        {
            if (!_inicializado)
            {
                await InicializarAsync();
                return;
            }

            try
            {
                var configuracion = await _configuracionService.ObtenerAsync();
                _simboloMoneda = string.IsNullOrWhiteSpace(configuracion.Moneda)
                    ? "$"
                    : configuracion.Moneda.Trim();

                Avisar(nameof(SimboloMoneda));

                foreach (var linea in Lineas)
                    linea.ActualizarFormateador(monto => Formato.Moneda(monto, _simboloMoneda));

                await CargarLocalizacionesAsync();
                await RecargarCatalogoAsync();
                await CargarMetodosPagoAsync();
                await RecargarVentasHoyAsync();
                ActualizarTotalesYEstado();
            }
            catch
            {
                // Si falla, se conserva la configuracion que ya estaba cargada.
            }
        }

        public void AgregarPrimerResultado()
        {
            var primero = ProductosVisibles.FirstOrDefault(p => p.EsDisponible);
            if (primero is null)
                return;

            AgregarProducto(primero);

            // Se limpia la busqueda para que el siguiente producto se escriba de inmediato.
            if (_textoBusqueda.Length > 0)
                TextoBusqueda = string.Empty;
        }

        private void QuitarFiltros()
        {
            if (_textoBusqueda.Length > 0)
                TextoBusqueda = string.Empty;

            var todos = Categorias.FirstOrDefault(c => c.Id == 0);
            if (todos != null)
                SeleccionarCategoria(todos);
        }

        public void CerrarDialogo()
        {
            if (!_dialogoVisible && _dialogoAccionPrimaria == null)
                return;

            _dialogoVisible = false;
            _dialogoAccionPrimaria = null;
            Avisar(nameof(DialogoVisible));
        }

        private void FijarEstado(string estado)
        {
            if (_estadoTexto == estado)
                return;

            _estadoTexto = estado;
            Avisar(nameof(EstadoTexto));
        }

        private void FijarFechaHora(string texto)
        {
            if (_fechaHoraTexto == texto)
                return;

            _fechaHoraTexto = texto;
            Avisar(nameof(FechaHoraTexto));
        }

        // Carga las localizaciones activas y conserva la seleccionada si sigue activa.
        private async Task CargarLocalizacionesAsync()
        {
            int? seleccionadaPrevia = _localizacionSeleccionada?.Id;

            _cargandoLocalizacion = true;
            try
            {
                var localizaciones = await _localizacionService.ObtenerTodasAsync(soloActivas: true);
                Localizaciones.Clear();
                foreach (var localizacion in localizaciones)
                    Localizaciones.Add(new OpcionComboViewModel(localizacion.Id, localizacion.Nombre));

                var elegida = Localizaciones.FirstOrDefault(l => l.Id == seleccionadaPrevia)
                    ?? Localizaciones.FirstOrDefault();

                _localizacionSeleccionada = elegida;
                Avisar(nameof(LocalizacionSeleccionada));
                Avisar(nameof(TieneLocalizacionSeleccionada));
                Avisar(nameof(LocalizacionActualTexto));
            }
            finally
            {
                _cargandoLocalizacion = false;
            }
        }

        private async Task CambiarLocalizacionAsync()
        {
            if (!_inicializado || _localizacionSeleccionada is null)
                return;

            try
            {
                await RecargarCatalogoAsync();
            }
            catch
            {
                // Si falla la recarga, el dialogo de error se muestra al intentar cobrar.
            }
        }

        private async Task RecargarCatalogoAsync()
        {
            int version = ++_versionCatalogo;
            var localizacion = _localizacionSeleccionada;
            if (localizacion is null)
            {
                _todosLosProductos.Clear();
                _productosPorId.Clear();
                ProductosVisibles.Clear();
                Lineas.Clear();
                Categorias.Clear();
                _categoriaSeleccionada = null;
                ActualizarTotalesYEstado();
                return;
            }

            int localizacionId = localizacion.Id;
            bool cambioLocalizacion = _localizacionIdCargada.HasValue && _localizacionIdCargada != localizacionId;
            var lineasPrevias = Lineas.Select(l => (l.ProductoId, l.Cantidad)).ToList();

            var todos = await _productoService.ObtenerActivosAsync();
            if (version != _versionCatalogo || _localizacionSeleccionada?.Id != localizacionId)
                return;

            // Solo se ofrece lo disponible y con precio valido en la localizacion elegida.
            var productos = todos
                .Where(p =>
                {
                    var precioLocal = p.ObtenerPrecioLocalizacion(localizacionId);
                    return precioLocal != null && precioLocal.Disponible && precioLocal.Precio > 0m;
                })
                .ToList();

            int categoriaPrevia = _categoriaSeleccionada?.Id ?? 0;

            var categoriasActivas = productos
                .Where(p => p.Categoria != null)
                .Select(p => (Id: p.Categoria!.Id, Nombre: p.Categoria!.Nombre))
                .Distinct()
                .OrderBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            _todosLosProductos.Clear();
            _productosPorId.Clear();

            foreach (var producto in productos)
            {
                var vm = new ProductoVentaViewModel(producto, localizacionId, _simboloMoneda);
                _todosLosProductos.Add(vm);
                _productosPorId[vm.Id] = vm;
            }

            var conteosPorCategoria = productos
                .Where(p => p.Categoria != null)
                .GroupBy(p => p.Categoria!.Id)
                .ToDictionary(g => g.Key, g => g.Count());

            Categorias.Clear();
            var todas = new CategoriaFiltroViewModel(0, "Todos", productos.Count);
            Categorias.Add(todas);
            foreach (var categoria in categoriasActivas)
            {
                int cantidad = conteosPorCategoria.TryGetValue(categoria.Id, out int conteo) ? conteo : 0;
                Categorias.Add(new CategoriaFiltroViewModel(categoria.Id, categoria.Nombre, cantidad));
            }

            _categoriaSeleccionada = Categorias.FirstOrDefault(c => c.Id == categoriaPrevia) ?? todas;
            foreach (var categoria in Categorias)
                categoria.FijarSeleccionada(ReferenceEquals(categoria, _categoriaSeleccionada));

            // El ticket se reconstruye con los precios de la localizacion actual:
            // se conservan cantidades y se quitan productos que aqui no se ofrecen.
            int productosRetirados = 0;
            Lineas.Clear();
            foreach (var (productoId, cantidad) in lineasPrevias)
            {
                if (!_productosPorId.TryGetValue(productoId, out var producto) || producto.EsAgotado)
                {
                    productosRetirados++;
                    continue;
                }

                decimal cantidadFinal = Math.Min(cantidad, Math.Round(producto.StockActual, 2, MidpointRounding.AwayFromZero));
                if (cantidadFinal <= 0)
                {
                    productosRetirados++;
                    continue;
                }

                var linea = new LineaTicketViewModel(producto, monto => Formato.Moneda(monto, _simboloMoneda));
                linea.FijarCantidad(cantidadFinal);
                producto.FijarCantidadEnTicket(cantidadFinal);
                Lineas.Add(linea);
            }

            _localizacionIdCargada = localizacionId;

            AplicarFiltro();
            ActualizarTotalesYEstado();

            if (cambioLocalizacion)
            {
                if (lineasPrevias.Count > 0)
                {
                    string detalle = productosRetirados > 0
                        ? (productosRetirados == 1
                            ? "Se quitó 1 producto que no está disponible en esta localización."
                            : $"Se quitaron {productosRetirados} productos que no están disponibles en esta localización.")
                        : "Revisa el total antes de cobrar.";
                    MostrarDialogoExito(
                        "Localización cambiada",
                        $"Se actualizaron los precios del ticket para «{localizacion.Nombre}».",
                        detalle);
                }
                else
                {
                    FijarEstado($"Vendiendo en {localizacion.Nombre}");
                }
            }
        }

        private void AplicarFiltro()
        {
            string consulta = Formato.NormalizarBusqueda(_textoBusqueda);
            string[] terminos = consulta.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int categoriaId = _categoriaSeleccionada?.Id ?? 0;

            var filtrados = new List<ProductoVentaViewModel>();
            foreach (var producto in _todosLosProductos)
            {
                if (categoriaId != 0 && producto.CategoriaId != categoriaId)
                    continue;

                if (terminos.Length > 0)
                {
                    string nombre = Formato.NormalizarBusqueda(producto.Nombre);
                    bool coincide = true;
                    foreach (string termino in terminos)
                    {
                        if (!nombre.Contains(termino, StringComparison.Ordinal))
                        {
                            coincide = false;
                            break;
                        }
                    }
                    if (!coincide)
                        continue;
                }

                filtrados.Add(producto);
            }

            ProductosVisibles.Clear();
            foreach (var producto in filtrados)
                ProductosVisibles.Add(producto);

            Avisar(nameof(CantidadProductosVisiblesTexto));
            Avisar(nameof(FiltroActivo));
            Avisar(nameof(CatalogoVacio));
            Avisar(nameof(SinResultados));
            Avisar(nameof(ConProductosVisibles));
            QuitarFiltrosCommand.AvisarCambio();
        }

        private void SeleccionarCategoria(CategoriaFiltroViewModel categoria)
        {
            _categoriaSeleccionada = categoria;
            foreach (var item in Categorias)
                item.FijarSeleccionada(ReferenceEquals(item, categoria));
            AplicarFiltro();
        }

        private async Task CargarMetodosPagoAsync()
        {
            int? seleccionadoPrevio = _metodoSeleccionado?.Id;
            var metodos = await _metodoPagoService.ObtenerTodosAsync(soloActivos: true);

            MetodosPago.Clear();
            foreach (var metodo in metodos)
                MetodosPago.Add(new MetodoPagoOpcionViewModel(metodo));

            var elegido = MetodosPago.FirstOrDefault(m => m.Id == seleccionadoPrevio)
                ?? MetodosPago.FirstOrDefault(m => m.EsPredeterminado)
                ?? MetodosPago.FirstOrDefault();

            SeleccionarMetodoPago(elegido);
        }

        private void SeleccionarMetodoPago(MetodoPagoOpcionViewModel? metodo)
        {
            if (metodo is null)
                return;

            foreach (var item in MetodosPago)
                item.FijarSeleccionado(ReferenceEquals(item, metodo));

            _metodoSeleccionado = metodo;
            Avisar(nameof(EsPagoEfectivo));
            Avisar(nameof(MostrarSeccionEfectivo));
            ActualizarMontosRapidos();
            ActualizarPago();
        }

        private void AgregarProducto(ProductoVentaViewModel producto)
        {
            if (producto.EsAgotado)
                return;

            var linea = Lineas.FirstOrDefault(l => l.ProductoId == producto.Id);
            if (linea is null)
            {
                decimal cantidadInicial = Math.Min(1m, producto.StockActual);
                if (cantidadInicial <= 0)
                    return;

                linea = new LineaTicketViewModel(producto, monto => Formato.Moneda(monto, _simboloMoneda));
                linea.FijarCantidad(cantidadInicial);
                Lineas.Add(linea);
            }
            else
            {
                linea.FijarStockMaximo(producto.StockActual);
                decimal nueva = Math.Min(Math.Round(linea.Cantidad + 1m, 2), producto.StockActual);
                if (nueva <= linea.Cantidad)
                    return;
                linea.FijarCantidad(nueva);
            }

            producto.FijarCantidadEnTicket(linea.Cantidad);
            ActualizarTotalesYEstado();
        }

        // Quita una unidad del ticket desde la tarjeta del catalogo.
        private void QuitarProducto(ProductoVentaViewModel producto)
        {
            var linea = Lineas.FirstOrDefault(l => l.ProductoId == producto.Id);
            if (linea is null)
                return;

            DisminuirLinea(linea);
        }

        private void AumentarLinea(LineaTicketViewModel linea)
        {
            if (!_productosPorId.TryGetValue(linea.ProductoId, out var producto))
                return;

            linea.FijarStockMaximo(producto.StockActual);
            decimal nueva = Math.Min(Math.Round(linea.Cantidad + 1m, 2), producto.StockActual);
            if (nueva <= linea.Cantidad)
                return;

            linea.FijarCantidad(nueva);
            producto.FijarCantidadEnTicket(nueva);
            ActualizarTotalesYEstado();
        }

        private void DisminuirLinea(LineaTicketViewModel linea)
        {
            decimal nueva = Math.Round(linea.Cantidad - 1m, 2);
            if (nueva <= 0)
            {
                QuitarLinea(linea);
                return;
            }

            linea.FijarCantidad(nueva);
            if (_productosPorId.TryGetValue(linea.ProductoId, out var producto))
                producto.FijarCantidadEnTicket(nueva);
            ActualizarTotalesYEstado();
        }

        private void QuitarLinea(LineaTicketViewModel linea)
        {
            if (!Lineas.Remove(linea))
                return;

            if (_productosPorId.TryGetValue(linea.ProductoId, out var producto))
                producto.FijarCantidadEnTicket(0);
            ActualizarTotalesYEstado();
        }

        private void LimpiarTicket()
        {
            if (Lineas.Count > 0)
                Lineas.Clear();

            foreach (var producto in _todosLosProductos)
                producto.FijarCantidadEnTicket(0);

            if (_recibidoTexto.Length > 0)
            {
                _recibidoTexto = string.Empty;
                Avisar(nameof(RecibidoTexto));
                Avisar(nameof(MostrarPlaceholderRecibido));
            }

            ActualizarTotalesYEstado();
        }

        private void ActualizarTotalesYEstado()
        {
            decimal total = 0;
            foreach (var linea in Lineas)
                total += linea.Importe;

            _total = total;
            Avisar(nameof(Total));
            Avisar(nameof(TotalTexto));
            Avisar(nameof(TieneLineas));
            Avisar(nameof(TicketVacio));
            Avisar(nameof(ResumenTicket));
            Avisar(nameof(TextoBotonCobrar));
            Avisar(nameof(ResumenEstado));
            Avisar(nameof(MostrarSeccionEfectivo));
            Avisar(nameof(CantidadProductosVisiblesTexto));
            LimpiarTicketCommand.AvisarCambio();

            ActualizarMontosRapidos();
            ActualizarPago();
        }

        private void ActualizarPago()
        {
            decimal cambio = 0;
            bool faltante = false;

            if (EsPagoEfectivo && TieneLineas)
            {
                decimal? recibido = Formato.ParsearMonto(_recibidoTexto);
                if (recibido.HasValue)
                {
                    if (recibido.Value < _total)
                    {
                        faltante = true;
                        cambio = _total - recibido.Value;
                    }
                    else
                    {
                        cambio = recibido.Value - _total;
                    }
                }
            }

            _cambio = cambio;
            _cambioEsFaltante = faltante;

            Avisar(nameof(CambioTexto));
            Avisar(nameof(CambioEsFaltante));
            Avisar(nameof(PuedeCobrar));
            Avisar(nameof(MostrarPlaceholderRecibido));
            CobrarCommand.AvisarCambio();
        }

        private void ActualizarMontosRapidos()
        {
            MontosRapidos.Clear();

            if (!EsPagoEfectivo || !TieneLineas || _total <= 0)
                return;

            MontosRapidos.Add(new MontoRapidoViewModel("Monto exacto", _total, esExacto: true));

            decimal siguiente100 = (Math.Floor(_total / 100m) + 1m) * 100m;
            decimal siguiente500 = (Math.Floor(_total / 500m) + 1m) * 500m;
            if (siguiente500 == siguiente100)
                siguiente500 += 500m;

            MontosRapidos.Add(new MontoRapidoViewModel(Formato.Moneda(siguiente100, _simboloMoneda), siguiente100, esExacto: false));
            MontosRapidos.Add(new MontoRapidoViewModel(Formato.Moneda(siguiente500, _simboloMoneda), siguiente500, esExacto: false));
        }

        private void AplicarMontoRapido(MontoRapidoViewModel monto)
        {
            RecibidoTexto = monto.Monto == decimal.Truncate(monto.Monto)
                ? monto.Monto.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
                : monto.Monto.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private async Task CobrarAsync()
        {
            if (!PuedeCobrar || _metodoSeleccionado is null)
                return;

            var metodo = _metodoSeleccionado;
            int? localizacionId = _localizacionSeleccionada?.Id;
            string? localizacionNombre = _localizacionSeleccionada?.Nombre;
            decimal totalVenta = _total;
            var carrito = Lineas
                .Select(l => new Carrito { IdProducto = l.ProductoId, Cantidad = l.Cantidad })
                .ToList();

            decimal? recibido = EsPagoEfectivo
                ? (Formato.ParsearMonto(_recibidoTexto) ?? totalVenta)
                : null;
            decimal cambio = recibido.HasValue ? Math.Max(0, recibido.Value - totalVenta) : 0;
            bool eraEfectivo = EsPagoEfectivo;

            Venta? venta = null;
            string? tituloError = null;
            string? mensajeError = null;

            _cobrando = true;
            Avisar(nameof(PuedeCobrar));
            CobrarCommand.AvisarCambio();
            try
            {
                venta = await _ventaService.VentaARealizarAsync(carrito, metodo.Id, localizacionId);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or StockInsuficienteException or NoEncontradoException)
            {
                tituloError = "No se pudo cobrar";
                mensajeError = ex.Message;
            }
            catch (Exception)
            {
                tituloError = "No se pudo cobrar";
                mensajeError = "Ocurrió un error inesperado al guardar la venta. Revisa el registro e inténtalo de nuevo.";
            }
            finally
            {
                _cobrando = false;
                Avisar(nameof(PuedeCobrar));
                CobrarCommand.AvisarCambio();
            }

            if (venta is null)
            {
                try
                {
                    await RecargarCatalogoAsync();
                }
                catch
                {
                    // Si falla la recarga se mantiene el catalogo actual.
                }

                MostrarDialogoError(
                    tituloError ?? "No se pudo cobrar",
                    mensajeError ?? "Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            LimpiarTicket();
            try
            {
                await RecargarCatalogoAsync();
            }
            catch
            {
                // La venta ya quedo guardada; si falla la recarga se refresca al reiniciar.
            }

            try
            {
                await RecargarVentasHoyAsync();
            }
            catch
            {
                // El resumen del dia se vuelve a calcular al abrir "Ventas de hoy".
            }

            string detalle = $"Venta #{venta.Id} · {metodo.Nombre}";
            if (!string.IsNullOrWhiteSpace(localizacionNombre))
                detalle += $" · {localizacionNombre}";
            if (eraEfectivo && recibido.HasValue)
            {
                detalle += $"\nRecibido {Formato.Moneda(recibido.Value, _simboloMoneda)} · Cambio {Formato.Moneda(cambio, _simboloMoneda)}";
            }

            MostrarDialogoExito("Venta cobrada", Formato.Moneda(venta.Total, _simboloMoneda), detalle);
        }

        private async Task RecargarVentasHoyAsync()
        {
            _ventasHoy.Clear();
            _ventasHoy.AddRange(await _ventaService.ObtenerPorFechaAsync(DateOnly.FromDateTime(DateTime.Now)));

            _ventasHoyCantidad = _ventasHoy.Count;
            _ventasHoyTotal = _ventasHoy.Sum(v => v.Total);

            VentasDia.Clear();
            foreach (var venta in _ventasHoy)
                VentasDia.Add(new VentaDiaViewModel(venta, monto => Formato.Moneda(monto, _simboloMoneda)));

            Avisar(nameof(VentasHoyTotalTexto));
            Avisar(nameof(ResumenHoyTitulo));
            Avisar(nameof(ResumenHoyDetalle));
            Avisar(nameof(VentasDiaResumen));
            Avisar(nameof(VentasDiaVacio));
        }

        private async Task AbrirVentasDiaAsync()
        {
            try
            {
                await RecargarVentasHoyAsync();
            }
            catch (Exception)
            {
                MostrarDialogoError(
                    "No se pudieron cargar las ventas de hoy",
                    "Revisa la base de datos e inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            VentasDiaVisible = true;
        }

        private void PedirAnulacion(VentaDiaViewModel venta)
        {
            MostrarConfirmacion(
                $"Anular venta {venta.NumeroTexto}",
                $"¿Seguro que quieres anular la venta {venta.NumeroTexto} por {venta.TotalTexto}?",
                "El stock de los productos se devolverá automáticamente.",
                "Sí, anular",
                () => AnularVentaAsync(venta));
        }

        private async Task AnularVentaAsync(VentaDiaViewModel venta)
        {
            try
            {
                await _ventaService.AnularVentaAsync(venta.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo anular la venta", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo anular la venta", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarCatalogoAsync();
                await RecargarVentasHoyAsync();
            }
            catch
            {
                // La anulacion ya quedo guardada; se refresca al reabrir la lista.
            }
        }

        private void MostrarDialogoExito(string titulo, string mensaje, string detalle) =>
            AbrirDialogo(TipoDialogo.Exito, titulo, mensaje, detalle, "Nueva venta");

        private void MostrarDialogoError(string titulo, string mensaje, string detalle) =>
            AbrirDialogo(TipoDialogo.Error, titulo, mensaje, detalle, "Entendido");

        private void MostrarConfirmacion(string titulo, string mensaje, string detalle, string textoPrimario, Func<Task> accion) =>
            AbrirDialogo(TipoDialogo.Confirmacion, titulo, mensaje, detalle, textoPrimario, accion);

        private void AbrirDialogo(TipoDialogo tipo, string titulo, string mensaje, string detalle, string textoPrimario, Func<Task>? accionPrimaria = null)
        {
            _dialogoTipo = tipo;
            _dialogoTitulo = titulo;
            _dialogoMensaje = mensaje;
            _dialogoDetalle = detalle;
            _dialogoTextoPrimario = textoPrimario;
            _dialogoAccionPrimaria = accionPrimaria;
            _dialogoVisible = true;

            Avisar(nameof(DialogoVisible));
            Avisar(nameof(DialogoTipo));
            Avisar(nameof(DialogoTitulo));
            Avisar(nameof(DialogoMensaje));
            Avisar(nameof(DialogoDetalle));
            Avisar(nameof(DialogoTieneDetalle));
            Avisar(nameof(DialogoTextoPrimario));
            Avisar(nameof(DialogoTieneSecundario));
            Avisar(nameof(DialogoIconoClave));
        }

        private async Task EjecutarDialogoPrimarioAsync()
        {
            var accion = _dialogoAccionPrimaria;
            CerrarDialogo();
            if (accion != null)
                await accion();
        }
    }
}
