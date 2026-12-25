using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;
using Microsoft.Win32;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Logica de la pantalla Productos: catalogo, filtros, alta/edicion, fotos, categorias,
    // localizaciones y actualizacion masiva de precios por region.
    public sealed class ProductosViewModel : ObservableObject
    {
        private readonly ProductoService _productoService;
        private readonly CategoriaService _categoriaService;
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly LocalizacionService _localizacionService;

        private readonly List<Producto> _productos = new();
        private readonly List<ProductoItemViewModel> _todos = new();
        private readonly List<Categoria> _categorias = new();

        private string _simboloMoneda = "$";
        private bool _inicializado;
        private bool _cargando = true;

        private string _textoBusqueda = string.Empty;
        private CategoriaFiltroViewModel? _categoriaSeleccionada;
        private bool _incluirInactivos;
        private string _resumenProductos = "Cargando...";

        // Localizacion visible en la lista y usada en el formulario.
        private OpcionComboViewModel? _localizacionSeleccionada;
        private bool _cargandoLocalizacion;

        // Formulario de nuevo producto o edicion
        private bool _formularioVisible;
        private string _formularioTitulo = "Nuevo producto";
        private string _formularioSubtitulo = string.Empty;
        private int? _idEnEdicion;
        private int _localizacionFormularioId;
        private string _localizacionFormularioNombre = string.Empty;
        private bool _disponibleFormulario = true;
        private string _stockActualTexto = string.Empty;
        private string _nombre = string.Empty;
        private CategoriaOpcionViewModel? _categoriaSeleccionadaFormulario;
        private string _precioTexto = string.Empty;
        private string _costoTexto = string.Empty;
        private string _stockInicialTexto = string.Empty;
        private string _stockMinimoTexto = string.Empty;
        private string _unidadMedida = string.Empty;
        private string? _imagenRutaFormulario;
        private BitmapImage? _imagenPreview;
        private string? _rutaFotoNueva;
        private string? _rutaFotoAnterior;
        private string _errorFormulario = string.Empty;
        private bool _tieneErrorFormulario;
        private bool _errorNombre;
        private bool _errorCategoria;
        private bool _errorPrecio;
        private bool _errorCosto;
        private bool _errorStockInicial;
        private bool _errorStockMinimo;

        // Actualizacion masiva de precios por localizacion
        private bool _actualizacionVisible;
        private int _actualizacionLocalizacionId;
        private string _actualizacionLocalizacionNombre = string.Empty;
        private OpcionComboViewModel? _modoActualizacionSeleccionado;
        private string _porcentajeActualizacionTexto = "50";
        private bool _redondearAlEntero = true;
        private bool _previewVigente;
        private bool _calculandoActualizacion;
        private string _errorActualizacion = string.Empty;
        private bool _tieneErrorActualizacion;
        private string _resumenActualizacion = string.Empty;

        // Panel de categorias
        private bool _categoriasVisible;
        private string _nuevaCategoriaNombre = string.Empty;
        private string _errorCategorias = string.Empty;
        private bool _tieneErrorCategorias;
        private bool _errorNuevaCategoria;
        private string _avisoCategorias = string.Empty;
        private bool _tieneAvisoCategorias;

        // Dialogo de exito, error o confirmacion
        private bool _dialogoVisible;
        private TipoDialogo _dialogoTipo;
        private string _dialogoTitulo = string.Empty;
        private string _dialogoMensaje = string.Empty;
        private string _dialogoDetalle = string.Empty;
        private string _dialogoTextoPrimario = "Entendido";
        private Func<Task>? _dialogoAccionPrimaria;

        public ProductosViewModel(
            ProductoService productoService,
            CategoriaService categoriaService,
            ConfiguracionNegocioService configuracionService,
            LocalizacionService localizacionService)
        {
            _productoService = productoService;
            _categoriaService = categoriaService;
            _configuracionService = configuracionService;
            _localizacionService = localizacionService;

            ModosActualizacion.Add(new OpcionComboViewModel(0, "Margen sobre el costo"));
            ModosActualizacion.Add(new OpcionComboViewModel(1, "Ajuste al precio actual"));
            _modoActualizacionSeleccionado = ModosActualizacion[0];

            SeleccionarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaFiltroViewModel categoria)
                    SeleccionarCategoria(categoria);
            });
            LimpiarBusquedaCommand = new RelayCommand(_ => TextoBusqueda = string.Empty);
            QuitarFiltrosCommand = new RelayCommand(_ => QuitarFiltros(), _ => FiltroActivo);
            MostrarInactivosCommand = new RelayCommand(_ => IncluirInactivos = true);
            NuevoProductoCommand = new RelayCommand(_ => AbrirFormularioNuevo());
            EditarProductoCommand = new RelayCommand(p =>
            {
                if (p is ProductoItemViewModel item)
                    AbrirFormularioEdicion(item);
            });
            PedirDesactivarProductoCommand = new RelayCommand(p =>
            {
                if (p is ProductoItemViewModel item && item.Activo)
                    PedirDesactivarProducto(item);
            });
            ReactivarProductoCommand = new AsyncRelayCommand(p =>
                p is ProductoItemViewModel item ? ReactivarProductoAsync(item) : Task.CompletedTask);
            GuardarProductoCommand = new AsyncRelayCommand(_ => GuardarFormularioAsync());
            CerrarFormularioCommand = new RelayCommand(_ => CerrarFormulario());
            ElegirFotoCommand = new RelayCommand(_ => ElegirFoto());
            QuitarFotoCommand = new RelayCommand(_ => QuitarFoto());

            AbrirCategoriasCommand = new RelayCommand(_ => AbrirCategorias());
            CerrarCategoriasCommand = new RelayCommand(_ => CerrarCategorias());
            AgregarCategoriaCommand = new AsyncRelayCommand(_ => AgregarCategoriaAsync());
            IniciarRenombrarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaGestionViewModel item)
                    IniciarRenombrarCategoria(item);
            });
            GuardarNombreCategoriaCommand = new AsyncRelayCommand(p =>
                p is CategoriaGestionViewModel item ? GuardarNombreCategoriaAsync(item) : Task.CompletedTask);
            CancelarRenombrarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaGestionViewModel item)
                {
                    item.CancelarEdicion();
                    LimpiarErrorCategorias();
                }
            });
            PedirDesactivarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaGestionViewModel item && item.Activa)
                    PedirDesactivarCategoria(item);
            });
            ReactivarCategoriaCommand = new AsyncRelayCommand(p =>
                p is CategoriaGestionViewModel item ? ReactivarCategoriaAsync(item) : Task.CompletedTask);

            DialogoPrimarioCommand = new AsyncRelayCommand(_ => EjecutarDialogoPrimarioAsync());
            DialogoSecundarioCommand = new RelayCommand(_ => CerrarDialogo());

            AbrirActualizacionPreciosCommand = new AsyncRelayCommand(_ => AbrirActualizacionPreciosAsync());
            CalcularVistaPreviaCommand = new AsyncRelayCommand(_ => CalcularVistaPreviaAsync());
            AplicarActualizacionCommand = new AsyncRelayCommand(_ => AplicarActualizacionAsync());
            CerrarActualizacionCommand = new RelayCommand(_ => CerrarActualizacion());
        }

        public ObservableCollection<ProductoItemViewModel> Productos { get; } = new();
        public ObservableCollection<CategoriaFiltroViewModel> Categorias { get; } = new();
        public ObservableCollection<CategoriaGestionViewModel> CategoriasGestion { get; } = new();
        public ObservableCollection<CategoriaOpcionViewModel> CategoriasFormulario { get; } = new();
        public ObservableCollection<OpcionComboViewModel> Localizaciones { get; } = new();
        public ObservableCollection<OpcionComboViewModel> ModosActualizacion { get; } = new();
        public ObservableCollection<PropuestaPrecioItemViewModel> Propuestas { get; } = new();

        public RelayCommand SeleccionarCategoriaCommand { get; }
        public RelayCommand LimpiarBusquedaCommand { get; }
        public RelayCommand QuitarFiltrosCommand { get; }
        public RelayCommand MostrarInactivosCommand { get; }
        public RelayCommand NuevoProductoCommand { get; }
        public RelayCommand EditarProductoCommand { get; }
        public RelayCommand PedirDesactivarProductoCommand { get; }
        public AsyncRelayCommand ReactivarProductoCommand { get; }
        public AsyncRelayCommand GuardarProductoCommand { get; }
        public RelayCommand CerrarFormularioCommand { get; }
        public RelayCommand ElegirFotoCommand { get; }
        public RelayCommand QuitarFotoCommand { get; }
        public RelayCommand AbrirCategoriasCommand { get; }
        public RelayCommand CerrarCategoriasCommand { get; }
        public AsyncRelayCommand AgregarCategoriaCommand { get; }
        public RelayCommand IniciarRenombrarCategoriaCommand { get; }
        public AsyncRelayCommand GuardarNombreCategoriaCommand { get; }
        public RelayCommand CancelarRenombrarCategoriaCommand { get; }
        public RelayCommand PedirDesactivarCategoriaCommand { get; }
        public AsyncRelayCommand ReactivarCategoriaCommand { get; }
        public AsyncRelayCommand DialogoPrimarioCommand { get; }
        public RelayCommand DialogoSecundarioCommand { get; }
        public AsyncRelayCommand AbrirActualizacionPreciosCommand { get; }
        public AsyncRelayCommand CalcularVistaPreviaCommand { get; }
        public AsyncRelayCommand AplicarActualizacionCommand { get; }
        public RelayCommand CerrarActualizacionCommand { get; }

        public string SimboloMoneda => _simboloMoneda;
        public string ResumenProductos => _resumenProductos;
        public string ResumenEstado => _resumenProductos;

        // Filtros y lista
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

        public bool IncluirInactivos
        {
            get => _incluirInactivos;
            set
            {
                if (PonSiCambia(ref _incluirInactivos, value))
                    AplicarFiltro();
            }
        }

        public bool FiltroActivo =>
            (_categoriaSeleccionada?.Id ?? 0) != 0
            || !string.IsNullOrWhiteSpace(_textoBusqueda)
            || _incluirInactivos;

        // Hay productos inactivos que el filtro actual esta escondiendo.
        public bool HayInactivosOcultos => CalcularHayInactivosOcultos();

        private bool CalcularHayInactivosOcultos()
        {
            if (_incluirInactivos)
                return false;

            int categoriaId = _categoriaSeleccionada?.Id ?? 0;
            string[] terminos = Formato.NormalizarBusqueda(_textoBusqueda)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return _todos.Any(p => p.EsInactivo
                && (categoriaId == 0 || p.CategoriaId == categoriaId)
                && CoincideBusqueda(p, terminos, incluirCategoria: false));
        }

        private static bool CoincideBusqueda(ProductoItemViewModel producto, string[] terminos, bool incluirCategoria)
        {
            if (terminos.Length == 0)
                return true;

            string texto = incluirCategoria
                ? Formato.NormalizarBusqueda($"{producto.Nombre} {producto.CategoriaNombre}")
                : Formato.NormalizarBusqueda(producto.Nombre);
            foreach (string termino in terminos)
            {
                if (!texto.Contains(termino, StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        public bool Cargando => _cargando;
        public bool ListaVacia => !_cargando && Productos.Count == 0;
        public bool HayProductos => !_cargando && Productos.Count > 0;
        public bool CatalogoVacio => !_cargando && _todos.Count == 0;
        public bool SinResultados => !_cargando && _todos.Count > 0 && Productos.Count == 0;
        public string IconoVacioClave => _todos.Count == 0 ? "package" : "search";

        public string TituloVacio
        {
            get
            {
                if (_todos.Count == 0)
                    return "Aún no hay productos";

                if (!string.IsNullOrWhiteSpace(_textoBusqueda))
                    return "Sin resultados";

                if (CalcularHayInactivosOcultos())
                    return "No hay productos activos aquí";

                if ((_categoriaSeleccionada?.Id ?? 0) != 0)
                    return "No hay productos en esta categoría";

                return "No hay productos para mostrar";
            }
        }

        public string MensajeVacio
        {
            get
            {
                if (_todos.Count == 0)
                    return "Agrega tu primer producto para que aparezca en Vender. Si aún no tienes categorías, créalas primero en «Categorías».";

                if (!string.IsNullOrWhiteSpace(_textoBusqueda))
                    return "Ningún producto coincide con la búsqueda. Prueba con otro nombre o quita los filtros.";

                if (CalcularHayInactivosOcultos())
                    return "Aquí solo hay productos inactivos. Marca «Mostrar inactivos» para verlos o agrega uno nuevo.";

                if ((_categoriaSeleccionada?.Id ?? 0) != 0)
                    return "Agrega un producto nuevo o elige otra categoría.";

                return "Prueba con otro filtro.";
            }
        }

        // ===== Localizacion visible =====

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

                if (!_cargandoLocalizacion)
                    ReconstruirItemsLocalizacion();
            }
        }

        public bool TieneLocalizacionSeleccionada => _localizacionSeleccionada != null;
        public string LocalizacionActualTexto => _localizacionSeleccionada != null
            ? $"Precios y disponibilidad en {_localizacionSeleccionada.Nombre}"
            : "Selecciona una localización";

        private int LocalizacionIdActual => _localizacionSeleccionada?.Id ?? 0;

        // ===== Formulario =====

        public bool FormularioVisible
        {
            get => _formularioVisible;
            private set => PonSiCambia(ref _formularioVisible, value);
        }

        public string FormularioTitulo => _formularioTitulo;
        public string FormularioSubtitulo => _formularioSubtitulo;
        public bool EsFormularioEdicion => _idEnEdicion.HasValue;
        public bool EsFormularioNuevo => !_idEnEdicion.HasValue;
        public string StockActualTexto => _stockActualTexto;
        public string LocalizacionFormularioNombre => _localizacionFormularioNombre;
        public string TextoDisponibleFormulario => $"Disponible para vender en {_localizacionFormularioNombre}";

        public bool DisponibleFormulario
        {
            get => _disponibleFormulario;
            set => PonSiCambia(ref _disponibleFormulario, value);
        }

        // ===== Actualizacion masiva de precios =====

        public bool ActualizacionVisible
        {
            get => _actualizacionVisible;
            private set => PonSiCambia(ref _actualizacionVisible, value);
        }

        public string ActualizacionLocalizacionNombre => _actualizacionLocalizacionNombre;
        public bool CalculandoActualizacion => _calculandoActualizacion;

        public OpcionComboViewModel? ModoActualizacionSeleccionado
        {
            get => _modoActualizacionSeleccionado;
            set
            {
                if (!PonSiCambia(ref _modoActualizacionSeleccionado, value))
                    return;

                Avisar(nameof(EsModoMargen));
                Avisar(nameof(AyudaPorcentaje));
                InvalidarVistaPrevia();
            }
        }

        public bool EsModoMargen => (_modoActualizacionSeleccionado?.Id ?? 0) == 0;

        public string PorcentajeActualizacionTexto
        {
            get => _porcentajeActualizacionTexto;
            set
            {
                string limpio = LimpiarPorcentaje(value);
                if (!PonSiCambia(ref _porcentajeActualizacionTexto, limpio))
                    return;

                Avisar(nameof(AyudaPorcentaje));
                InvalidarVistaPrevia();
            }
        }

        public string AyudaPorcentaje
        {
            get
            {
                string valor = _porcentajeActualizacionTexto.Length == 0 ? "?" : _porcentajeActualizacionTexto;
                return EsModoMargen
                    ? $"Precio nuevo = costo + {valor} % del costo."
                    : $"Precio nuevo = precio actual ajustado en {valor} %. Usa un número negativo para bajar precios.";
            }
        }

        public bool RedondearAlEntero
        {
            get => _redondearAlEntero;
            set
            {
                if (!PonSiCambia(ref _redondearAlEntero, value))
                    return;

                InvalidarVistaPrevia();
            }
        }

        public string ErrorActualizacion => _errorActualizacion;
        public bool TieneErrorActualizacion => _tieneErrorActualizacion;
        public string ResumenActualizacion => _resumenActualizacion;
        public bool TieneResumenActualizacion => _resumenActualizacion.Length > 0;
        public bool HayPropuestas => Propuestas.Count > 0;
        public bool SinPropuestas => Propuestas.Count == 0;

        public string Nombre
        {
            get => _nombre;
            set
            {
                if (PonSiCambia(ref _nombre, value ?? string.Empty))
                    Avisar(nameof(InicialFotoFormulario));
            }
        }

        public string InicialFotoFormulario
        {
            get
            {
                string limpio = _nombre.Trim();
                return limpio.Length > 0 ? limpio[..1].ToUpperInvariant() : "?";
            }
        }

        public CategoriaOpcionViewModel? CategoriaSeleccionada
        {
            get => _categoriaSeleccionadaFormulario;
            set
            {
                if (PonSiCambia(ref _categoriaSeleccionadaFormulario, value))
                    Avisar(nameof(MostrarPlaceholderCategoria));
            }
        }

        public bool MostrarPlaceholderCategoria => _categoriaSeleccionadaFormulario is null;

        public bool SinCategoriasFormulario => CategoriasFormulario.Count == 0;

        public string PrecioTexto
        {
            get => _precioTexto;
            set => FijarNumero(ref _precioTexto, value);
        }

        public string CostoTexto
        {
            get => _costoTexto;
            set => FijarNumero(ref _costoTexto, value);
        }

        public string StockInicialTexto
        {
            get => _stockInicialTexto;
            set => FijarNumero(ref _stockInicialTexto, value);
        }

        public string StockMinimoTexto
        {
            get => _stockMinimoTexto;
            set => FijarNumero(ref _stockMinimoTexto, value);
        }

        public string UnidadMedida
        {
            get => _unidadMedida;
            set => PonSiCambia(ref _unidadMedida, value ?? string.Empty);
        }

        public BitmapImage? ImagenPreview => _imagenPreview;
        public bool TieneImagenFormulario => _imagenPreview != null;
        public bool SinImagenFormulario => _imagenPreview == null;
        public string NombreFotoFormulario => TieneImagenFormulario
            ? Path.GetFileName(_imagenRutaFormulario) ?? "Foto seleccionada"
            : "Sin foto seleccionada";

        public string ErrorFormulario => _errorFormulario;
        public bool TieneErrorFormulario => _tieneErrorFormulario;
        public bool ErrorNombre => _errorNombre;
        public bool ErrorCategoria => _errorCategoria;
        public bool ErrorPrecio => _errorPrecio;
        public bool ErrorCosto => _errorCosto;
        public bool ErrorStockInicial => _errorStockInicial;
        public bool ErrorStockMinimo => _errorStockMinimo;

        // Panel de categorias
        public bool CategoriasVisible
        {
            get => _categoriasVisible;
            private set => PonSiCambia(ref _categoriasVisible, value);
        }

        public string NuevaCategoriaNombre
        {
            get => _nuevaCategoriaNombre;
            set
            {
                if (PonSiCambia(ref _nuevaCategoriaNombre, value ?? string.Empty))
                    Avisar(nameof(MostrarPlaceholderNuevaCategoria));
            }
        }

        public bool MostrarPlaceholderNuevaCategoria => string.IsNullOrEmpty(_nuevaCategoriaNombre);

        public string ErrorCategorias => _errorCategorias;
        public bool TieneErrorCategorias => _tieneErrorCategorias;
        public bool ErrorNuevaCategoria => _errorNuevaCategoria;
        public string AvisoCategorias => _avisoCategorias;
        public bool TieneAvisoCategorias => _tieneAvisoCategorias;
        public bool SinCategorias => CategoriasGestion.Count == 0;

        // Dialogo
        public bool DialogoVisible => _dialogoVisible;
        public TipoDialogo DialogoTipo => _dialogoTipo;
        public string DialogoTitulo => _dialogoTitulo;
        public string DialogoMensaje => _dialogoMensaje;
        public string DialogoDetalle => _dialogoDetalle;
        public bool DialogoTieneDetalle => !string.IsNullOrWhiteSpace(_dialogoDetalle);
        public string DialogoTextoPrimario => _dialogoTextoPrimario;
        public bool DialogoTieneSecundario => _dialogoTipo is TipoDialogo.Confirmacion or TipoDialogo.ConfirmacionPrimaria;
        public bool DialogoEsPeligro => _dialogoTipo is TipoDialogo.Error or TipoDialogo.Confirmacion;
        public bool DialogoEsConfirmacion => _dialogoTipo == TipoDialogo.Confirmacion;
        public bool DialogoEsConfirmacionPrimaria => _dialogoTipo == TipoDialogo.ConfirmacionPrimaria;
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

                await RecargarDatosAsync();
                _inicializado = true;
            }
            catch
            {
                // Si la carga inicial falla, se vuelve a intentar al abrir el modulo.
                _cargando = false;
                Avisar(nameof(Cargando));
                Avisar(nameof(ListaVacia));
                Avisar(nameof(CatalogoVacio));
            }
        }

        public async Task RefrescarAsync()
        {
            if (!_inicializado)
            {
                await InicializarAsync();
                if (!_inicializado)
                {
                    MostrarDialogoError(
                        "No se pudieron cargar los productos",
                        "Revisa la base de datos e inténtalo de nuevo.",
                        string.Empty);
                    return;
                }
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch (Exception)
            {
                _cargando = false;
                Avisar(nameof(Cargando));
                Avisar(nameof(ListaVacia));
                Avisar(nameof(CatalogoVacio));
                MostrarDialogoError(
                    "No se pudieron cargar los productos",
                    "Revisa la base de datos e inténtalo de nuevo.",
                    string.Empty);
            }
        }

        private async Task RecargarDatosAsync()
        {
            var categorias = await _categoriaService.ObtenerTodasAsync(soloActivas: false);
            var productos = await _productoService.ObtenerTodosAsync();
            var localizaciones = await _localizacionService.ObtenerTodasAsync(soloActivas: true);

            _categorias.Clear();
            _categorias.AddRange(categorias);
            _productos.Clear();
            _productos.AddRange(productos);

            int seleccionadaPrevia = _localizacionSeleccionada?.Id ?? 0;
            _cargandoLocalizacion = true;
            try
            {
                Localizaciones.Clear();
                foreach (var localizacion in localizaciones)
                    Localizaciones.Add(new OpcionComboViewModel(localizacion.Id, localizacion.Nombre));

                _localizacionSeleccionada = Localizaciones.FirstOrDefault(l => l.Id == seleccionadaPrevia)
                    ?? Localizaciones.FirstOrDefault(l =>
                        localizaciones.Any(x => x.Id == l.Id && x.EsBase))
                    ?? Localizaciones.FirstOrDefault();
            }
            finally
            {
                _cargandoLocalizacion = false;
            }

            Avisar(nameof(LocalizacionSeleccionada));
            Avisar(nameof(TieneLocalizacionSeleccionada));
            Avisar(nameof(LocalizacionActualTexto));

            ReconstruirItemsLocalizacion();

            if (_cargando)
            {
                _cargando = false;
                Avisar(nameof(Cargando));
            }

            ReconstruirCategoriasFiltro();
            ReconstruirCategoriasGestion();
            AplicarFiltro();
            ActualizarResumen();
        }

        // Vuelve a armar la lista con los precios, costos y disponibilidad de la localizacion elegida.
        private void ReconstruirItemsLocalizacion()
        {
            int localizacionId = LocalizacionIdActual;

            _todos.Clear();
            foreach (var producto in _productos
                         .OrderBy(p => p.Activo ? 0 : 1)
                         .ThenBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                _todos.Add(new ProductoItemViewModel(producto, localizacionId, _simboloMoneda));
            }

            AplicarFiltro();
            ActualizarResumen();
        }

        private void ReconstruirCategoriasFiltro()
        {
            int categoriaPrevia = _categoriaSeleccionada?.Id ?? 0;
            var idsConProductos = _todos.Select(p => p.CategoriaId).ToHashSet();

            Categorias.Clear();
            var todas = new CategoriaFiltroViewModel(0, "Todos");
            Categorias.Add(todas);

            foreach (var categoria in _categorias
                         .Where(c => c.Activo || idsConProductos.Contains(c.Id))
                         .OrderBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                string nombre = categoria.Activo ? categoria.Nombre : $"{categoria.Nombre} (inactiva)";
                Categorias.Add(new CategoriaFiltroViewModel(categoria.Id, nombre));
            }

            _categoriaSeleccionada = Categorias.FirstOrDefault(c => c.Id == categoriaPrevia) ?? todas;
            foreach (var categoria in Categorias)
                categoria.FijarSeleccionada(ReferenceEquals(categoria, _categoriaSeleccionada));
        }

        private void ReconstruirCategoriasGestion()
        {
            CategoriasGestion.Clear();
            foreach (var categoria in _categorias
                         .OrderByDescending(c => c.Activo)
                         .ThenBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                int total = _productos.Count(p => p.CategoriaId == categoria.Id);
                CategoriasGestion.Add(new CategoriaGestionViewModel(categoria.Id, categoria.Nombre, categoria.Activo, total));
            }

            Avisar(nameof(SinCategorias));
        }

        private void ActualizarResumen()
        {
            int activos = _todos.Count(p => p.Activo);
            int inactivos = _todos.Count - activos;
            int agotados = _todos.Count(p => p.Activo && p.EsAgotado);
            int stockBajo = _todos.Count(p => p.Activo && p.EsStockBajo);

            if (_todos.Count == 0)
            {
                _resumenProductos = "Sin productos registrados";
            }
            else
            {
                var partes = new List<string>();
                if (activos == 0)
                    partes.Add("Sin productos activos");
                else
                    partes.Add(activos == 1 ? "1 producto activo" : $"{activos} productos activos");
                if (inactivos > 0)
                    partes.Add(inactivos == 1 ? "1 inactivo" : $"{inactivos} inactivos");
                if (agotados > 0)
                    partes.Add(agotados == 1 ? "1 agotado" : $"{agotados} agotados");
                if (stockBajo > 0)
                    partes.Add(stockBajo == 1 ? "1 con stock bajo" : $"{stockBajo} con stock bajo");
                _resumenProductos = string.Join(" · ", partes);
            }

            Avisar(nameof(ResumenProductos));
            Avisar(nameof(ResumenEstado));
        }

        private void SeleccionarCategoria(CategoriaFiltroViewModel categoria)
        {
            _categoriaSeleccionada = categoria;
            foreach (var item in Categorias)
                item.FijarSeleccionada(ReferenceEquals(item, categoria));

            AplicarFiltro();
        }

        private void AplicarFiltro()
        {
            string consulta = Formato.NormalizarBusqueda(_textoBusqueda);
            string[] terminos = consulta.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int categoriaId = _categoriaSeleccionada?.Id ?? 0;

            var filtrados = new List<ProductoItemViewModel>();
            foreach (var producto in _todos)
            {
                if (!_incluirInactivos && !producto.Activo)
                    continue;
                if (categoriaId != 0 && producto.CategoriaId != categoriaId)
                    continue;

                if (!CoincideBusqueda(producto, terminos, incluirCategoria: true))
                    continue;

                filtrados.Add(producto);
            }

            Productos.Clear();
            foreach (var producto in filtrados)
                Productos.Add(producto);

            Avisar(nameof(ListaVacia));
            Avisar(nameof(HayProductos));
            Avisar(nameof(CatalogoVacio));
            Avisar(nameof(SinResultados));
            Avisar(nameof(TituloVacio));
            Avisar(nameof(MensajeVacio));
            Avisar(nameof(FiltroActivo));
            Avisar(nameof(HayInactivosOcultos));
            Avisar(nameof(IconoVacioClave));
            QuitarFiltrosCommand.AvisarCambio();
        }

        private void QuitarFiltros()
        {
            if (_textoBusqueda.Length > 0)
                TextoBusqueda = string.Empty;
            if (_incluirInactivos)
                IncluirInactivos = false;

            var todos = Categorias.FirstOrDefault(c => c.Id == 0);
            if (todos != null)
                SeleccionarCategoria(todos);
        }

        // ===== Formulario de producto =====

        private void AbrirFormularioNuevo()
        {
            _idEnEdicion = null;
            _rutaFotoNueva = null;
            _rutaFotoAnterior = null;
            _localizacionFormularioId = LocalizacionIdActual;
            _localizacionFormularioNombre = _localizacionSeleccionada?.Nombre ?? "Sin localización";
            DisponibleFormulario = true;
            _formularioTitulo = "Nuevo producto";
            _formularioSubtitulo = _localizacionSeleccionada != null
                ? $"Se guardará con su precio y costo en {_localizacionSeleccionada.Nombre}."
                : "Al guardarlo aparecerá en el catálogo de Vender.";
            Nombre = string.Empty;
            PrecioTexto = string.Empty;
            CostoTexto = string.Empty;
            StockInicialTexto = string.Empty;
            StockMinimoTexto = string.Empty;
            UnidadMedida = string.Empty;
            _stockActualTexto = string.Empty;
            EstablecerImagenFormulario(null);
            CargarCategoriasFormulario(categoriaActualId: null, seleccionarUnica: true);
            LimpiarErrorFormulario();

            Avisar(nameof(FormularioTitulo));
            Avisar(nameof(FormularioSubtitulo));
            Avisar(nameof(EsFormularioEdicion));
            Avisar(nameof(EsFormularioNuevo));
            Avisar(nameof(StockActualTexto));
            Avisar(nameof(LocalizacionFormularioNombre));
            Avisar(nameof(TextoDisponibleFormulario));
            Avisar(nameof(DisponibleFormulario));
            FormularioVisible = true;
        }

        private void AbrirFormularioEdicion(ProductoItemViewModel item)
        {
            _idEnEdicion = item.Id;
            _rutaFotoNueva = null;
            _rutaFotoAnterior = item.ImagenRuta;
            _localizacionFormularioId = LocalizacionIdActual;
            _localizacionFormularioNombre = _localizacionSeleccionada?.Nombre ?? "Sin localización";
            DisponibleFormulario = item.TienePrecioLocalizacion ? item.DisponibleEnLocalizacion : true;
            _formularioTitulo = "Editar producto";
            _formularioSubtitulo = _localizacionSeleccionada != null
                ? $"Precio, costo y disponibilidad en {_localizacionSeleccionada.Nombre}."
                : "Los cambios se aplican al catálogo de Vender.";
            Nombre = item.Nombre;
            PrecioTexto = item.TienePrecioLocalizacion
                ? item.PrecioVenta.ToString("0.##", CultureInfo.InvariantCulture)
                : string.Empty;
            CostoTexto = item.TienePrecioLocalizacion && item.CostoUnitario > 0
                ? item.CostoUnitario.ToString("0.##", CultureInfo.InvariantCulture)
                : string.Empty;
            StockInicialTexto = string.Empty;
            StockMinimoTexto = item.StockMinimo > 0 ? item.StockMinimo.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
            UnidadMedida = item.UnidadMedida ?? string.Empty;
            _stockActualTexto = item.UnidadMedida is null
                ? Formato.Cantidad(item.StockActual)
                : $"{Formato.Cantidad(item.StockActual)} {item.UnidadMedida}";
            EstablecerImagenFormulario(item.ImagenRuta);
            CargarCategoriasFormulario(item.CategoriaId, seleccionarUnica: false);
            LimpiarErrorFormulario();

            Avisar(nameof(FormularioTitulo));
            Avisar(nameof(FormularioSubtitulo));
            Avisar(nameof(EsFormularioEdicion));
            Avisar(nameof(EsFormularioNuevo));
            Avisar(nameof(StockActualTexto));
            Avisar(nameof(LocalizacionFormularioNombre));
            Avisar(nameof(TextoDisponibleFormulario));
            Avisar(nameof(DisponibleFormulario));
            FormularioVisible = true;
        }

        private void CargarCategoriasFormulario(int? categoriaActualId, bool seleccionarUnica)
        {
            CategoriasFormulario.Clear();
            int? idSeleccion = null;

            foreach (var categoria in _categorias
                         .Where(c => c.Activo)
                         .OrderBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                CategoriasFormulario.Add(new CategoriaOpcionViewModel(categoria.Id, categoria.Nombre));
                if (categoriaActualId.HasValue && categoria.Id == categoriaActualId.Value)
                    idSeleccion = categoria.Id;
            }

            // Si el producto usa una categoria inactiva, se muestra para no perderla al editar.
            if (categoriaActualId.HasValue && !idSeleccion.HasValue)
            {
                var actual = _categorias.FirstOrDefault(c => c.Id == categoriaActualId.Value);
                if (actual != null)
                {
                    CategoriasFormulario.Add(new CategoriaOpcionViewModel(actual.Id, $"{actual.Nombre} (inactiva)"));
                    idSeleccion = actual.Id;
                }
            }

            if (idSeleccion.HasValue)
                CategoriaSeleccionada = CategoriasFormulario.FirstOrDefault(o => o.Id == idSeleccion.Value);
            else if (seleccionarUnica && CategoriasFormulario.Count == 1)
                CategoriaSeleccionada = CategoriasFormulario[0];
            else
                CategoriaSeleccionada = null;

            Avisar(nameof(SinCategoriasFormulario));
        }

        private void EstablecerImagenFormulario(string? ruta)
        {
            _imagenRutaFormulario = string.IsNullOrWhiteSpace(ruta) ? null : ruta.Trim();
            _imagenPreview = Imagenes.Cargar(_imagenRutaFormulario);
            Avisar(nameof(ImagenPreview));
            Avisar(nameof(TieneImagenFormulario));
            Avisar(nameof(SinImagenFormulario));
            Avisar(nameof(NombreFotoFormulario));
        }

        private void ElegirFoto()
        {
            var dialogo = new OpenFileDialog
            {
                Title = "Elegir foto del producto",
                Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Todos los archivos|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialogo.ShowDialog() != true)
                return;

            string? copia = null;
            try
            {
                copia = Imagenes.CopiarFotoProducto(dialogo.FileName);
                var preview = Imagenes.Cargar(copia);
                if (preview is null)
                {
                    Imagenes.EliminarFotoPropia(copia);
                    MostrarErrorFormulario("No se pudo leer la imagen. Prueba con una foto JPG o PNG.");
                    return;
                }

                // Si ya se habia elegido otra foto en este mismo formulario, se descarta.
                if (!string.IsNullOrEmpty(_rutaFotoNueva))
                    Imagenes.EliminarFotoPropia(_rutaFotoNueva);

                _rutaFotoNueva = copia;
                LimpiarErrorFormulario();
                EstablecerImagenFormulario(copia);
            }
            catch (Exception)
            {
                if (copia != null)
                    Imagenes.EliminarFotoPropia(copia);
                MostrarErrorFormulario("No se pudo cargar la foto. Inténtalo de nuevo.");
            }
        }

        private void QuitarFoto()
        {
            if (!string.IsNullOrEmpty(_rutaFotoNueva))
            {
                Imagenes.EliminarFotoPropia(_rutaFotoNueva);
                _rutaFotoNueva = null;
            }

            EstablecerImagenFormulario(null);
        }

        public void CerrarFormulario() => CerrarFormulario(conservarFotoNueva: false);

        private void CerrarFormulario(bool conservarFotoNueva)
        {
            if (!_formularioVisible)
                return;

            if (!conservarFotoNueva && !string.IsNullOrEmpty(_rutaFotoNueva))
                Imagenes.EliminarFotoPropia(_rutaFotoNueva);

            _rutaFotoNueva = null;
            _rutaFotoAnterior = null;
            FormularioVisible = false;
            _idEnEdicion = null;
            LimpiarErrorFormulario();
        }

        private async Task GuardarFormularioAsync()
        {
            if (!_formularioVisible)
                return;

            if (!ValidarFormulario(out string nombre, out int categoriaId, out decimal precio, out decimal costo,
                    out decimal stockInicial, out decimal stockMinimo, out string? unidad))
            {
                return;
            }

            bool eraEdicion = _idEnEdicion.HasValue;
            string? imagenRuta = string.IsNullOrWhiteSpace(_imagenRutaFormulario) ? null : _imagenRutaFormulario;
            string? fotoAnterior = eraEdicion ? _rutaFotoAnterior : null;
            int? localizacionId = _localizacionFormularioId > 0 ? _localizacionFormularioId : null;
            bool disponible = _disponibleFormulario;

            try
            {
                if (_idEnEdicion.HasValue)
                {
                    var producto = new Producto
                    {
                        Id = _idEnEdicion.Value,
                        Nombre = nombre,
                        CategoriaId = categoriaId,
                        StockMinimo = stockMinimo,
                        UnidadMedida = unidad,
                        ImagenRuta = imagenRuta
                    };
                    await _productoService.ModificarAsync(producto, costo, precio, disponible, localizacionId);
                }
                else
                {
                    var producto = new Producto
                    {
                        Nombre = nombre,
                        CategoriaId = categoriaId,
                        StockActual = stockInicial,
                        StockMinimo = stockMinimo,
                        UnidadMedida = unidad,
                        ImagenRuta = imagenRuta,
                        Activo = true
                    };
                    await _productoService.AgregarAsync(producto, costo, precio, disponible, localizacionId);
                }
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorFormulario(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorFormulario("No se pudo guardar el producto. Inténtalo de nuevo.");
                return;
            }

            CerrarFormulario(conservarFotoNueva: true);

            // Si la foto cambio, se borra la anterior solo si era una copia de la app.
            if (eraEdicion && !string.IsNullOrEmpty(fotoAnterior)
                && !string.Equals(fotoAnterior, imagenRuta, StringComparison.OrdinalIgnoreCase))
            {
                Imagenes.EliminarFotoPropia(fotoAnterior);
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // El producto ya quedo guardado; se refresca al volver a abrir el modulo.
            }

            if (eraEdicion)
            {
                MostrarDialogoExito(
                    "Producto actualizado",
                    $"Los cambios de «{nombre}» ya se aplicaron.",
                    "El stock no cambió; se modifica con entradas, ventas y ajustes en Inventario.");
            }
            else
            {
                string detalle = stockInicial > 0
                    ? $"Se registró en Inventario una entrada por {Formato.Cantidad(stockInicial)} como stock inicial."
                    : string.Empty;
                MostrarDialogoExito("Producto agregado", $"«{nombre}» ya está disponible en el catálogo.", detalle);
            }
        }

        private bool ValidarFormulario(out string nombre, out int categoriaId, out decimal precio, out decimal costo,
            out decimal stockInicial, out decimal stockMinimo, out string? unidad)
        {
            nombre = Nombre.Trim();
            categoriaId = CategoriaSeleccionada?.Id ?? 0;
            precio = 0;
            costo = 0;
            stockInicial = 0;
            stockMinimo = 0;
            unidad = string.IsNullOrWhiteSpace(UnidadMedida) ? null : UnidadMedida.Trim();

            LimpiarErrorFormulario();

            if (nombre.Length == 0)
            {
                MostrarErrorFormulario("Escribe el nombre del producto.", nameof(ErrorNombre));
                return false;
            }

            if (CategoriaSeleccionada is null)
            {
                MostrarErrorFormulario(CategoriasFormulario.Count == 0
                    ? "Primero crea una categoría con el botón «Categorías»."
                    : "Selecciona una categoría para el producto.", nameof(ErrorCategoria));
                return false;
            }

            decimal? precioIngresado = Formato.ParsearMonto(PrecioTexto);
            if (!precioIngresado.HasValue)
            {
                MostrarErrorFormulario("Escribe el precio de venta.", nameof(ErrorPrecio));
                return false;
            }
            if (precioIngresado.Value <= 0)
            {
                MostrarErrorFormulario("El precio de venta debe ser mayor a cero.", nameof(ErrorPrecio));
                return false;
            }
            precio = precioIngresado.Value;

            if (!string.IsNullOrWhiteSpace(CostoTexto))
            {
                decimal? costoIngresado = Formato.ParsearMonto(CostoTexto);
                if (!costoIngresado.HasValue || costoIngresado.Value < 0)
                {
                    MostrarErrorFormulario("Revisa el costo unitario: debe ser un número mayor o igual a cero.", nameof(ErrorCosto));
                    return false;
                }
                costo = costoIngresado.Value;
            }

            if (!_idEnEdicion.HasValue && !string.IsNullOrWhiteSpace(StockInicialTexto))
            {
                decimal? inicialIngresado = Formato.ParsearMonto(StockInicialTexto);
                if (!inicialIngresado.HasValue || inicialIngresado.Value < 0)
                {
                    MostrarErrorFormulario("Revisa el stock inicial: debe ser un número mayor o igual a cero.", nameof(ErrorStockInicial));
                    return false;
                }
                stockInicial = inicialIngresado.Value;
            }

            if (!string.IsNullOrWhiteSpace(StockMinimoTexto))
            {
                decimal? minimoIngresado = Formato.ParsearMonto(StockMinimoTexto);
                if (!minimoIngresado.HasValue || minimoIngresado.Value < 0)
                {
                    MostrarErrorFormulario("Revisa el stock mínimo: debe ser un número mayor o igual a cero.", nameof(ErrorStockMinimo));
                    return false;
                }
                stockMinimo = minimoIngresado.Value;
            }

            return true;
        }

        private void FijarNumero(ref string campo, string? valor, [System.Runtime.CompilerServices.CallerMemberName] string? propiedad = null)
        {
            string original = valor ?? string.Empty;
            string limpio = Formato.LimpiarNumero(original);
            if (campo != limpio)
            {
                campo = limpio;
                Avisar(propiedad);
            }
            else if (original != limpio)
            {
                Avisar(propiedad);
            }
        }

        // ===== Desactivar y reactivar productos =====

        private void PedirDesactivarProducto(ProductoItemViewModel item)
        {
            MostrarConfirmacion(
                "Desactivar producto",
                $"¿Quieres quitar «{item.Nombre}» del catálogo de Vender?",
                "No se borra: su historial y su stock se conservan, y puedes reactivarlo cuando quieras.",
                "Sí, desactivar",
                () => DesactivarProductoAsync(item));
        }

        private async Task DesactivarProductoAsync(ProductoItemViewModel item)
        {
            try
            {
                await _productoService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo desactivar el producto", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo desactivar el producto", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // El producto ya quedo desactivado; se refresca al volver a abrir el modulo.
            }

            MostrarDialogoExito(
                "Producto desactivado",
                $"«{item.Nombre}» ya no aparece en Vender.",
                "No se borró nada: puedes reactivarlo desde Productos cuando quieras.");
        }

        private async Task ReactivarProductoAsync(ProductoItemViewModel item)
        {
            try
            {
                await _productoService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo reactivar el producto", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo reactivar el producto", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // El producto ya quedo reactivado; se refresca al volver a abrir el modulo.
            }

            MostrarDialogoExito(
                "Producto reactivado",
                $"«{item.Nombre}» vuelve a estar disponible en Vender.",
                string.Empty);
        }

        // ===== Panel de categorias =====

        private void AbrirCategorias()
        {
            NuevaCategoriaNombre = string.Empty;
            LimpiarErrorCategorias();
            LimpiarAvisoCategorias();
            CategoriasVisible = true;
        }

        public void CerrarCategorias()
        {
            if (!_categoriasVisible)
                return;

            foreach (var categoria in CategoriasGestion)
                categoria.CancelarEdicion();

            CategoriasVisible = false;
            LimpiarErrorCategorias();
            LimpiarAvisoCategorias();
        }

        private async Task AgregarCategoriaAsync()
        {
            string nombre = NuevaCategoriaNombre.Trim();
            if (nombre.Length == 0)
            {
                MostrarErrorCategorias("Escribe el nombre de la nueva categoría.", nameof(ErrorNuevaCategoria));
                return;
            }

            if (_categorias.Any(c => string.Equals(c.Nombre.Trim(), nombre, StringComparison.CurrentCultureIgnoreCase)))
            {
                MostrarErrorCategorias($"Ya existe una categoría llamada «{nombre}».", nameof(ErrorNuevaCategoria));
                return;
            }

            try
            {
                await _categoriaService.AgregarAsync(nombre);
            }
            catch (ReglaNegocioException ex)
            {
                MostrarErrorCategorias(ex.Message, nameof(ErrorNuevaCategoria));
                return;
            }
            catch (Exception)
            {
                MostrarErrorCategorias("No se pudo agregar la categoría. Inténtalo de nuevo.");
                return;
            }

            NuevaCategoriaNombre = string.Empty;
            LimpiarErrorCategorias();

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // La categoria ya quedo guardada; se refresca al volver a abrir el modulo.
            }

            MostrarAvisoCategorias($"Se agregó la categoría «{nombre}».");
        }

        private void IniciarRenombrarCategoria(CategoriaGestionViewModel item)
        {
            foreach (var categoria in CategoriasGestion)
            {
                if (!ReferenceEquals(categoria, item) && categoria.EnEdicion)
                    categoria.CancelarEdicion();
            }

            item.IniciarEdicion();
            LimpiarErrorCategorias();
            LimpiarAvisoCategorias();
        }

        private async Task GuardarNombreCategoriaAsync(CategoriaGestionViewModel item)
        {
            if (!item.EnEdicion)
                return;

            string nuevo = item.NombreEditable.Trim();
            if (nuevo.Length == 0)
            {
                MostrarErrorCategorias("El nombre de la categoría no puede quedar vacío.", null, item);
                return;
            }

            if (string.Equals(nuevo, item.Nombre, StringComparison.Ordinal))
            {
                item.CancelarEdicion();
                LimpiarErrorCategorias();
                return;
            }

            if (_categorias.Any(c => c.Id != item.Id && string.Equals(c.Nombre.Trim(), nuevo, StringComparison.CurrentCultureIgnoreCase)))
            {
                MostrarErrorCategorias($"Ya existe una categoría llamada «{nuevo}».", null, item);
                return;
            }

            try
            {
                await _categoriaService.RenombrarAsync(item.Id, nuevo);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorCategorias(ex.Message, null, item);
                return;
            }
            catch (Exception)
            {
                MostrarErrorCategorias("No se pudo renombrar la categoría. Inténtalo de nuevo.", null, item);
                return;
            }

            LimpiarErrorCategorias();
            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // El nombre ya quedo guardado; se refresca al volver a abrir el modulo.
            }

            MostrarAvisoCategorias($"La categoría ahora se llama «{nuevo}».");
        }

        private void PedirDesactivarCategoria(CategoriaGestionViewModel item)
        {
            string detalle = item.TotalProductos > 0
                ? $"La usan {item.ProductosTexto}. Esos productos siguen disponibles en Vender y no se modifican."
                : "No se borra: puedes reactivarla cuando quieras.";
            MostrarConfirmacion(
                "Desactivar categoría",
                $"¿Quieres desactivar «{item.Nombre}»?",
                detalle,
                "Sí, desactivar",
                () => DesactivarCategoriaAsync(item));
        }

        private async Task DesactivarCategoriaAsync(CategoriaGestionViewModel item)
        {
            try
            {
                await _categoriaService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo desactivar la categoría", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo desactivar la categoría", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // La categoria ya quedo desactivada; se refresca al volver a abrir el modulo.
            }

            MostrarAvisoCategorias($"«{item.Nombre}» ya no está disponible al crear productos; los productos que la usan siguen a la venta.");
        }

        private async Task ReactivarCategoriaAsync(CategoriaGestionViewModel item)
        {
            try
            {
                await _categoriaService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo reactivar la categoría", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo reactivar la categoría", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // La categoria ya quedo reactivada; se refresca al volver a abrir el modulo.
            }

            MostrarAvisoCategorias($"«{item.Nombre}» vuelve a estar disponible al crear productos.");
        }

        // ===== Actualizacion masiva de precios por localizacion =====

        private async Task AbrirActualizacionPreciosAsync()
        {
            if (_localizacionSeleccionada is null)
            {
                MostrarDialogoError(
                    "Sin localización",
                    "Selecciona una localización activa para actualizar sus precios.",
                    string.Empty);
                return;
            }

            _actualizacionLocalizacionId = _localizacionSeleccionada.Id;
            _actualizacionLocalizacionNombre = _localizacionSeleccionada.Nombre;
            _modoActualizacionSeleccionado = ModosActualizacion[0];
            _porcentajeActualizacionTexto = "50";
            _redondearAlEntero = true;
            _previewVigente = false;
            Propuestas.Clear();
            LimpiarErrorActualizacion();

            Avisar(nameof(ActualizacionLocalizacionNombre));
            Avisar(nameof(ModoActualizacionSeleccionado));
            Avisar(nameof(EsModoMargen));
            Avisar(nameof(PorcentajeActualizacionTexto));
            Avisar(nameof(RedondearAlEntero));
            Avisar(nameof(AyudaPorcentaje));
            Avisar(nameof(HayPropuestas));
            Avisar(nameof(SinPropuestas));

            _resumenActualizacion = "Calculando vista previa…";
            Avisar(nameof(ResumenActualizacion));
            Avisar(nameof(TieneResumenActualizacion));

            ActualizacionVisible = true;
            await CalcularVistaPreviaAsync();
        }

        public void CerrarActualizacion()
        {
            if (!_actualizacionVisible)
                return;

            ActualizacionVisible = false;
            _previewVigente = false;
            Propuestas.Clear();
            LimpiarErrorActualizacion();
            _resumenActualizacion = string.Empty;
            Avisar(nameof(ResumenActualizacion));
            Avisar(nameof(TieneResumenActualizacion));
            Avisar(nameof(HayPropuestas));
            Avisar(nameof(SinPropuestas));
        }

        private static string LimpiarPorcentaje(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string original = texto.Trim();
            bool negativo = original.StartsWith('-');
            string limpio = Formato.LimpiarNumero(original);
            if (limpio.Length == 0)
                return negativo ? "-" : string.Empty;
            return negativo ? "-" + limpio : limpio;
        }

        private bool TryParsearPorcentaje(out decimal porcentaje)
        {
            porcentaje = 0m;
            string texto = _porcentajeActualizacionTexto.Trim();
            if (texto.Length == 0 || texto == "-")
                return false;
            return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out porcentaje);
        }

        private void InvalidarVistaPrevia()
        {
            if (!_actualizacionVisible || (!_previewVigente && Propuestas.Count == 0))
                return;

            _previewVigente = false;
            if (Propuestas.Count > 0)
                Propuestas.Clear();

            _resumenActualizacion = "Cambiaste los datos. Toca «Calcular vista previa» para ver los precios nuevos.";
            Avisar(nameof(ResumenActualizacion));
            Avisar(nameof(TieneResumenActualizacion));
            Avisar(nameof(HayPropuestas));
            Avisar(nameof(SinPropuestas));
        }

        private async Task CalcularVistaPreviaAsync()
        {
            if (!_actualizacionVisible)
                return;

            LimpiarErrorActualizacion();

            if (!TryParsearPorcentaje(out decimal porcentaje))
            {
                MostrarErrorActualizacion("Escribe un porcentaje válido (por ejemplo 50 o -10).");
                return;
            }

            bool modoMargen = EsModoMargen;
            if (!modoMargen && porcentaje <= -100m)
            {
                MostrarErrorActualizacion("El ajuste porcentual debe ser mayor a -100 %.");
                return;
            }
            if (modoMargen && porcentaje < 0m)
            {
                MostrarErrorActualizacion("El porcentaje de margen no puede ser negativo.");
                return;
            }

            _calculandoActualizacion = true;
            Avisar(nameof(CalculandoActualizacion));
            try
            {
                var modo = modoMargen
                    ? ModoActualizacionPrecios.MargenSobreCosto
                    : ModoActualizacionPrecios.AjustePorcentual;
                var propuesta = await _productoService.ObtenerPropuestaPreciosAsync(
                    _actualizacionLocalizacionId, modo, porcentaje, _redondearAlEntero);

                if (!_actualizacionVisible)
                    return;

                Propuestas.Clear();
                foreach (var item in propuesta)
                {
                    Propuestas.Add(new PropuestaPrecioItemViewModel(
                        item.ProductoId, item.Nombre, item.Costo, item.PrecioActual, item.PrecioNuevo, _simboloMoneda));
                }

                _previewVigente = true;
                int cambian = propuesta.Count(p => p.Cambia);
                if (propuesta.Count == 0)
                {
                    _resumenActualizacion = "No hay productos activos y disponibles en esta localización para actualizar.";
                }
                else
                {
                    string productosTexto = propuesta.Count == 1
                        ? "1 producto disponible"
                        : $"{propuesta.Count} productos disponibles";
                    string cambianTexto = cambian == 0
                        ? "ninguno cambia de precio"
                        : cambian == 1
                            ? "1 cambia de precio"
                            : $"{cambian} cambian de precio";
                    _resumenActualizacion = $"{productosTexto} · {cambianTexto}. Puedes corregir cualquier precio a mano.";
                }
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorActualizacion(ex.Message);
            }
            catch (Exception)
            {
                MostrarErrorActualizacion("No se pudo calcular la vista previa. Inténtalo de nuevo.");
            }
            finally
            {
                _calculandoActualizacion = false;
                Avisar(nameof(CalculandoActualizacion));
                Avisar(nameof(ResumenActualizacion));
                Avisar(nameof(TieneResumenActualizacion));
                Avisar(nameof(HayPropuestas));
                Avisar(nameof(SinPropuestas));
            }
        }

        private async Task AplicarActualizacionAsync()
        {
            LimpiarErrorActualizacion();

            if (!_previewVigente)
            {
                MostrarErrorActualizacion("Primero toca «Calcular vista previa» con los datos actuales.");
                return;
            }
            if (Propuestas.Count == 0)
            {
                MostrarErrorActualizacion("No hay productos disponibles en esta localización para actualizar.");
                return;
            }

            var preciosNuevos = new Dictionary<int, decimal>();
            bool hayInvalidos = false;
            foreach (var fila in Propuestas)
            {
                fila.ErrorPrecio = !fila.PrecioValido;
                if (fila.ErrorPrecio)
                    hayInvalidos = true;
            }
            if (hayInvalidos)
            {
                MostrarErrorActualizacion("Revisa los precios marcados: todos deben ser mayores a cero.");
                return;
            }

            foreach (var fila in Propuestas)
                preciosNuevos[fila.ProductoId] = fila.PrecioNuevo;

            int localizacionId = _actualizacionLocalizacionId;
            string nombreLocalizacion = _actualizacionLocalizacionNombre;

            int actualizados;
            try
            {
                actualizados = await _productoService.AplicarActualizacionPreciosAsync(localizacionId, preciosNuevos);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorActualizacion(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorActualizacion("No se pudieron guardar los precios. Inténtalo de nuevo.");
                return;
            }

            CerrarActualizacion();

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // Los precios ya quedaron guardados; se refresca al volver a abrir el modulo.
            }

            if (actualizados == 0)
            {
                MostrarDialogoExito(
                    "Sin cambios de precio",
                    $"Los precios de «{nombreLocalizacion}» ya coincidían con la vista previa.",
                    string.Empty);
            }
            else
            {
                MostrarDialogoExito(
                    "Precios actualizados",
                    actualizados == 1
                        ? $"Se actualizó 1 precio en «{nombreLocalizacion}»."
                        : $"Se actualizaron {actualizados} precios en «{nombreLocalizacion}».",
                    "El cambio ya se aplica al vender en esa localización. Las ventas anteriores conservan su precio.");
            }
        }

        private void MostrarErrorActualizacion(string mensaje)
        {
            _errorActualizacion = mensaje;
            _tieneErrorActualizacion = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorActualizacion));
            Avisar(nameof(TieneErrorActualizacion));
        }

        private void LimpiarErrorActualizacion() => MostrarErrorActualizacion(string.Empty);

        // ===== Mensajes y dialogo =====

        private void MostrarErrorFormulario(string mensaje, string? campo = null)
        {
            // Solo el campo que causo el error queda marcado en rojo.
            _errorNombre = campo == nameof(ErrorNombre);
            _errorCategoria = campo == nameof(ErrorCategoria);
            _errorPrecio = campo == nameof(ErrorPrecio);
            _errorCosto = campo == nameof(ErrorCosto);
            _errorStockInicial = campo == nameof(ErrorStockInicial);
            _errorStockMinimo = campo == nameof(ErrorStockMinimo);
            _errorFormulario = mensaje;
            _tieneErrorFormulario = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorFormulario));
            Avisar(nameof(TieneErrorFormulario));
            Avisar(nameof(ErrorNombre));
            Avisar(nameof(ErrorCategoria));
            Avisar(nameof(ErrorPrecio));
            Avisar(nameof(ErrorCosto));
            Avisar(nameof(ErrorStockInicial));
            Avisar(nameof(ErrorStockMinimo));
        }

        private void LimpiarErrorFormulario() => MostrarErrorFormulario(string.Empty);

        private void MostrarErrorCategorias(string mensaje, string? campo = null, CategoriaGestionViewModel? item = null)
        {
            _errorNuevaCategoria = campo == nameof(ErrorNuevaCategoria);
            foreach (var categoria in CategoriasGestion)
                categoria.ErrorNombre = ReferenceEquals(categoria, item);

            _errorCategorias = mensaje;
            _tieneErrorCategorias = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorCategorias));
            Avisar(nameof(TieneErrorCategorias));
            Avisar(nameof(ErrorNuevaCategoria));
            LimpiarAvisoCategorias();
        }

        private void LimpiarErrorCategorias() => MostrarErrorCategorias(string.Empty);

        private void MostrarAvisoCategorias(string mensaje)
        {
            _avisoCategorias = mensaje;
            _tieneAvisoCategorias = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(AvisoCategorias));
            Avisar(nameof(TieneAvisoCategorias));
        }

        private void LimpiarAvisoCategorias() => MostrarAvisoCategorias(string.Empty);

        private void MostrarDialogoExito(string titulo, string mensaje, string detalle) =>
            AbrirDialogo(TipoDialogo.Exito, titulo, mensaje, detalle, "Entendido");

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
            Avisar(nameof(DialogoEsPeligro));
            Avisar(nameof(DialogoEsConfirmacion));
            Avisar(nameof(DialogoEsConfirmacionPrimaria));
            Avisar(nameof(DialogoIconoClave));
        }

        public void CerrarDialogo()
        {
            if (!_dialogoVisible && _dialogoAccionPrimaria == null)
                return;

            _dialogoVisible = false;
            _dialogoAccionPrimaria = null;
            Avisar(nameof(DialogoVisible));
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
