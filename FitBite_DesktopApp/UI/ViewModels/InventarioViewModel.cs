using System.Collections.ObjectModel;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Pantalla Inventario: existencias con alertas, movimientos manuales e historial.
    public sealed class InventarioViewModel : ObservableObject
    {
        private readonly ProductoService _productoService;
        private readonly InventarioService _inventarioService;
        private readonly ConfiguracionNegocioService _configuracionService;

        private readonly List<InventarioStockItemViewModel> _todosLosItems = new();
        private readonly Dictionary<int, Producto> _productosPorId = new();

        private string _simboloMoneda = "$";
        private bool _inicializado;
        private bool _cargando = true;
        private bool _cargandoFiltros;

        private string _textoBusqueda = string.Empty;
        private string _filtroStock = "todos";
        private string _seccionActiva = "existencias";
        private int _alertasStock;
        private string _resumenInventario = "Cargando...";
        private string _resumenHistorial = string.Empty;
        private bool _cargandoHistorial = false;

        private OpcionComboViewModel? _filtroProductoHistorialSeleccionado;
        private OpcionComboViewModel? _filtroTipoHistorialSeleccionado;

        // Formulario de movimiento de stock
        private bool _formularioVisible;
        private OpcionComboViewModel? _productoSeleccionado;
        private PestanaViewModel _tipoSeleccionado;
        private string _cantidadTexto = string.Empty;
        private string _motivo = string.Empty;
        private string _errorFormulario = string.Empty;
        private bool _tieneErrorFormulario;
        private bool _errorProducto;
        private bool _errorCantidad;

        public InventarioViewModel(
            ProductoService productoService,
            InventarioService inventarioService,
            ConfiguracionNegocioService configuracionService)
        {
            _productoService = productoService;
            _inventarioService = inventarioService;
            _configuracionService = configuracionService;

            Secciones.Add(new PestanaViewModel("existencias", "Existencias"));
            Secciones.Add(new PestanaViewModel("historial", "Historial"));
            Secciones[0].FijarSeleccionada(true);

            FiltrosStock.Add(new PestanaViewModel("todos", "Todos"));
            FiltrosStock.Add(new PestanaViewModel("bajo", "Stock bajo"));
            FiltrosStock.Add(new PestanaViewModel("agotados", "Agotados"));
            FiltrosStock[0].FijarSeleccionada(true);

            TiposMovimiento.Add(new PestanaViewModel("entrada", "Entrada"));
            TiposMovimiento.Add(new PestanaViewModel("salida", "Salida"));
            TiposMovimiento.Add(new PestanaViewModel("ajuste", "Ajuste"));
            _tipoSeleccionado = TiposMovimiento[0];
            _tipoSeleccionado.FijarSeleccionada(true);

            FiltrosTipoHistorial.Add(new OpcionComboViewModel(0, "Todos los tipos"));
            FiltrosTipoHistorial.Add(new OpcionComboViewModel(1, "Entradas"));
            FiltrosTipoHistorial.Add(new OpcionComboViewModel(2, "Salidas"));
            _filtroTipoHistorialSeleccionado = FiltrosTipoHistorial[0];

            SeleccionarSeccionCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarSeccion(pestana);
            });
            SeleccionarFiltroStockCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarFiltroStock(pestana);
            });
            SeleccionarTipoMovimientoCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarTipoMovimiento(pestana);
            });
            LimpiarBusquedaCommand = new RelayCommand(_ => TextoBusqueda = string.Empty);
            QuitarFiltrosCommand = new RelayCommand(_ => QuitarFiltros(), _ => FiltroActivo);
            AbrirFormularioCommand = new RelayCommand(_ => AbrirFormulario(null));
            AbrirMovimientoProductoCommand = new RelayCommand(p =>
            {
                if (p is InventarioStockItemViewModel item)
                    AbrirFormulario(item.Id);
            });
            GuardarMovimientoCommand = new AsyncRelayCommand(_ => GuardarMovimientoAsync());
            CerrarFormularioCommand = new RelayCommand(_ => CerrarFormulario());
            QuitarFiltrosHistorialCommand = new RelayCommand(_ => QuitarFiltrosHistorial());
        }

        public ObservableCollection<InventarioStockItemViewModel> Productos { get; } = new();
        public ObservableCollection<InventarioMovimientoItemViewModel> Historial { get; } = new();
        public ObservableCollection<PestanaViewModel> Secciones { get; } = new();
        public ObservableCollection<PestanaViewModel> FiltrosStock { get; } = new();
        public ObservableCollection<PestanaViewModel> TiposMovimiento { get; } = new();
        public ObservableCollection<OpcionComboViewModel> ProductosFormulario { get; } = new();
        public ObservableCollection<OpcionComboViewModel> FiltrosProductoHistorial { get; } = new();
        public ObservableCollection<OpcionComboViewModel> FiltrosTipoHistorial { get; } = new();

        public RelayCommand SeleccionarSeccionCommand { get; }
        public RelayCommand SeleccionarFiltroStockCommand { get; }
        public RelayCommand SeleccionarTipoMovimientoCommand { get; }
        public RelayCommand LimpiarBusquedaCommand { get; }
        public RelayCommand QuitarFiltrosCommand { get; }
        public RelayCommand AbrirFormularioCommand { get; }
        public RelayCommand AbrirMovimientoProductoCommand { get; }
        public AsyncRelayCommand GuardarMovimientoCommand { get; }
        public RelayCommand CerrarFormularioCommand { get; }
        public RelayCommand QuitarFiltrosHistorialCommand { get; }

        public DialogoViewModel Dialogo { get; } = new();

        // ===== Encabezado y secciones =====

        public string SimboloMoneda => _simboloMoneda;
        public string ResumenInventario => _resumenInventario;
        public int AlertasStock => _alertasStock;
        public bool Cargando => _cargando;

        public string ResumenEstado
        {
            get
            {
                if (!_inicializado)
                    return "Cargando...";
                if (_todosLosItems.Count == 0)
                    return "Sin productos activos";
                if (_alertasStock == 0)
                    return "Stock al día";
                return _alertasStock == 1 ? "1 alerta de stock" : $"{_alertasStock} alertas de stock";
            }
        }

        public bool EsModoExistencias => _seccionActiva == "existencias";
        public bool EsModoHistorial => _seccionActiva == "historial";

        // ===== Existencias =====

        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set
            {
                string nuevo = value ?? string.Empty;
                if (_textoBusqueda == nuevo)
                    return;

                _textoBusqueda = nuevo;
                Avisar();
                Avisar(nameof(MostrarPlaceholderBusqueda));
                AplicarFiltroExistencias();
            }
        }

        public bool MostrarPlaceholderBusqueda => _textoBusqueda.Length == 0;
        public bool HayProductos => Productos.Count > 0;
        public bool ListaVacia => !_cargando && Productos.Count == 0;
        public bool FiltroActivo => _textoBusqueda.Length > 0 || _filtroStock != "todos";

        public string IconoVacioClave => "boxes";

        public string TituloVacio
        {
            get
            {
                if (_todosLosItems.Count == 0)
                    return "Aún no hay productos activos";
                return "No hay productos con este filtro";
            }
        }

        public string MensajeVacio
        {
            get
            {
                if (_todosLosItems.Count == 0)
                    return "Crea productos en el módulo Productos para empezar a controlar su stock.";
                return "Prueba con otro texto o quita los filtros para ver todos los productos.";
            }
        }

        // ===== Historial =====

        public bool CargandoHistorial => _cargandoHistorial;
        public bool HayHistorial => Historial.Count > 0;
        public bool HistorialVacio => !_cargandoHistorial && Historial.Count == 0;
        public string ResumenHistorial => _resumenHistorial;
        public bool FiltroHistorialActivo => (FiltroProductoHistorialSeleccionado?.Id ?? 0) > 0
            || (FiltroTipoHistorialSeleccionado?.Id ?? 0) > 0;

        public OpcionComboViewModel? FiltroProductoHistorialSeleccionado
        {
            get => _filtroProductoHistorialSeleccionado;
            set
            {
                if (ReferenceEquals(_filtroProductoHistorialSeleccionado, value))
                    return;

                _filtroProductoHistorialSeleccionado = value;
                Avisar();
                Avisar(nameof(FiltroHistorialActivo));
                if (!_cargandoFiltros)
                    _ = CargarHistorialAsync();
            }
        }

        public OpcionComboViewModel? FiltroTipoHistorialSeleccionado
        {
            get => _filtroTipoHistorialSeleccionado;
            set
            {
                if (ReferenceEquals(_filtroTipoHistorialSeleccionado, value))
                    return;

                _filtroTipoHistorialSeleccionado = value;
                Avisar();
                Avisar(nameof(FiltroHistorialActivo));
                if (!_cargandoFiltros)
                    _ = CargarHistorialAsync();
            }
        }

        public string TituloVacioHistorial => FiltroHistorialActivo
            ? "No hay movimientos con estos filtros"
            : "Sin movimientos todavía";

        public string MensajeVacioHistorial => FiltroHistorialActivo
            ? "Prueba con otro producto o tipo de movimiento."
            : "Cada entrada, salida o ajuste de stock quedará registrado aquí.";

        // ===== Formulario =====

        public bool FormularioVisible => _formularioVisible;
        public bool HayProductoSeleccionado => _productoSeleccionado != null;
        public bool MostrarPlaceholderProducto => _productoSeleccionado == null;

        public OpcionComboViewModel? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set
            {
                if (ReferenceEquals(_productoSeleccionado, value))
                    return;

                FijarProductoSeleccionado(value);
            }
        }

        public bool EsTipoEntrada => _tipoSeleccionado.Clave == "entrada";
        public bool EsTipoSalida => _tipoSeleccionado.Clave == "salida";
        public bool EsTipoAjuste => _tipoSeleccionado.Clave == "ajuste";

        public string EtiquetaCantidad => EsTipoAjuste ? "Nuevo stock *" : "Cantidad *";

        public string AyudaTipoMovimiento
        {
            get
            {
                if (_tipoSeleccionado.Clave == "entrada")
                    return "Suma unidades al stock actual. Úsalo al comprar mercadería o recibir pedidos.";
                if (_tipoSeleccionado.Clave == "salida")
                    return "Resta unidades del stock actual. Úsalo para merma, regalo o error de conteo.";
                return "Deja el stock en el conteo físico que escribas. Puede subir o bajar.";
            }
        }

        public string StockActualSeleccionadoTexto
        {
            get
            {
                if (_productoSeleccionado is null)
                    return string.Empty;

                if (!_productosPorId.TryGetValue(_productoSeleccionado.Id, out var producto))
                    return string.Empty;

                return $"Stock actual: {Formato.Cantidad(producto.StockActual)}{UnidadSufijo(producto)}";
            }
        }

        public string CantidadTexto
        {
            get => _cantidadTexto;
            set
            {
                string limpio = Formato.LimpiarNumero(value);
                if (_cantidadTexto == limpio)
                {
                    if (!string.Equals(value, limpio, StringComparison.Ordinal))
                        Avisar();
                    return;
                }

                _cantidadTexto = limpio;
                Avisar();
            }
        }

        public string Motivo
        {
            get => _motivo;
            set => PonSiCambia(ref _motivo, value ?? string.Empty);
        }

        public string ErrorFormulario => _errorFormulario;
        public bool TieneErrorFormulario => _tieneErrorFormulario;
        public bool ErrorProducto => _errorProducto;
        public bool ErrorCantidad => _errorCantidad;

        // ===== Carga de datos =====

        public async Task RefrescarAsync()
        {
            _cargando = true;
            Avisar(nameof(Cargando));

            try
            {
                if (!_inicializado)
                {
                    var configuracion = await _configuracionService.ObtenerAsync();
                    _simboloMoneda = string.IsNullOrWhiteSpace(configuracion.Moneda)
                        ? "$"
                        : configuracion.Moneda.Trim();
                    Avisar(nameof(SimboloMoneda));
                }

                await RecargarExistenciasAsync();
                await CargarHistorialAsync();
                _inicializado = true;
            }
            catch (Exception)
            {
                _resumenInventario = "Error al cargar";
                Avisar(nameof(ResumenInventario));
                Avisar(nameof(ResumenEstado));
                Dialogo.Error(
                    "No se pudo cargar el inventario",
                    "Revisa la base de datos y vuelve a intentarlo.",
                    string.Empty);
            }
            finally
            {
                _cargando = false;
                Avisar(nameof(Cargando));
                Avisar(nameof(HayProductos));
                Avisar(nameof(ListaVacia));
            }
        }

        private async Task RecargarExistenciasAsync()
        {
            var productos = await _productoService.ObtenerActivosAsync();
            _productosPorId.Clear();
            _todosLosItems.Clear();

            foreach (var producto in productos)
            {
                _productosPorId[producto.Id] = producto;
                _todosLosItems.Add(new InventarioStockItemViewModel(producto));
            }

            _todosLosItems.Sort((a, b) => string.Compare(a.Nombre, b.Nombre, StringComparison.CurrentCultureIgnoreCase));

            ReconstruirCombos(productos);
            ActualizarResumen();
            AplicarFiltroExistencias();
        }

        private void ReconstruirCombos(List<Producto> productos)
        {
            int productoPrevio = _filtroProductoHistorialSeleccionado?.Id ?? 0;
            int tipoPrevio = _filtroTipoHistorialSeleccionado?.Id ?? 0;

            _cargandoFiltros = true;

            ProductosFormulario.Clear();
            FiltrosProductoHistorial.Clear();
            FiltrosProductoHistorial.Add(new OpcionComboViewModel(0, "Todos los productos"));

            foreach (var producto in productos.OrderBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                string nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "Sin nombre" : producto.Nombre.Trim();
                ProductosFormulario.Add(new OpcionComboViewModel(producto.Id, nombre));
                FiltrosProductoHistorial.Add(new OpcionComboViewModel(producto.Id, nombre));
            }

            _filtroProductoHistorialSeleccionado = FiltrosProductoHistorial.FirstOrDefault(o => o.Id == productoPrevio)
                ?? FiltrosProductoHistorial[0];
            _filtroTipoHistorialSeleccionado = FiltrosTipoHistorial.FirstOrDefault(o => o.Id == tipoPrevio)
                ?? FiltrosTipoHistorial[0];

            _cargandoFiltros = false;

            Avisar(nameof(FiltroProductoHistorialSeleccionado));
            Avisar(nameof(FiltroTipoHistorialSeleccionado));
            Avisar(nameof(FiltroHistorialActivo));
        }

        private void ActualizarResumen()
        {
            int total = _todosLosItems.Count;
            int agotados = _todosLosItems.Count(i => i.EsAgotado);
            int bajos = _todosLosItems.Count(i => i.EsStockBajo);
            _alertasStock = agotados + bajos;

            if (total == 0)
            {
                _resumenInventario = "Sin productos activos";
            }
            else
            {
                string parteProductos = total == 1 ? "1 producto activo" : $"{total} productos activos";
                string parteBajos = bajos == 1 ? "1 con stock bajo" : $"{bajos} con stock bajo";
                string parteAgotados = agotados == 1 ? "1 agotado" : $"{agotados} agotados";
                _resumenInventario = $"{parteProductos} · {parteBajos} · {parteAgotados}";
            }

            Avisar(nameof(ResumenInventario));
            Avisar(nameof(AlertasStock));
            Avisar(nameof(ResumenEstado));
        }

        private void AplicarFiltroExistencias()
        {
            string consulta = Formato.NormalizarBusqueda(_textoBusqueda);
            string[] terminos = consulta.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            Productos.Clear();
            foreach (var item in _todosLosItems)
            {
                if (_filtroStock == "bajo" && !item.EsStockBajo)
                    continue;
                if (_filtroStock == "agotados" && !item.EsAgotado)
                    continue;

                if (terminos.Length > 0)
                {
                    string texto = Formato.NormalizarBusqueda(item.Nombre + " " + item.CategoriaNombre);
                    bool coincide = true;
                    foreach (string termino in terminos)
                    {
                        if (!texto.Contains(termino, StringComparison.Ordinal))
                        {
                            coincide = false;
                            break;
                        }
                    }
                    if (!coincide)
                        continue;
                }

                Productos.Add(item);
            }

            Avisar(nameof(HayProductos));
            Avisar(nameof(ListaVacia));
            Avisar(nameof(TituloVacio));
            Avisar(nameof(MensajeVacio));
            Avisar(nameof(FiltroActivo));
            QuitarFiltrosCommand.AvisarCambio();
        }

        private async Task CargarHistorialAsync()
        {
            if (_cargandoFiltros)
                return;

            _cargandoHistorial = true;
            Avisar(nameof(CargandoHistorial));
            Avisar(nameof(HistorialVacio));

            try
            {
                int? productoId = _filtroProductoHistorialSeleccionado is { Id: > 0 } opcionProducto
                    ? opcionProducto.Id
                    : null;
                TipoMovimientoInventario? tipo = _filtroTipoHistorialSeleccionado?.Id switch
                {
                    1 => TipoMovimientoInventario.Entrada,
                    2 => TipoMovimientoInventario.Salida,
                    _ => null
                };

                var movimientos = await _inventarioService.ObtenerHistorialAsync(productoId, null, null, tipo);
                Historial.Clear();
                foreach (var movimiento in movimientos)
                    Historial.Add(new InventarioMovimientoItemViewModel(movimiento));

                _resumenHistorial = Historial.Count == 1 ? "1 movimiento" : $"{Historial.Count} movimientos";
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                _resumenHistorial = "No se pudo cargar";
                Dialogo.Error("No se pudo cargar el historial", ex.Message, string.Empty);
            }
            catch (Exception)
            {
                _resumenHistorial = "No se pudo cargar";
                Dialogo.Error(
                    "No se pudo cargar el historial",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
            }
            finally
            {
                _cargandoHistorial = false;
                Avisar(nameof(CargandoHistorial));
                Avisar(nameof(HayHistorial));
                Avisar(nameof(HistorialVacio));
                Avisar(nameof(ResumenHistorial));
                Avisar(nameof(TituloVacioHistorial));
                Avisar(nameof(MensajeVacioHistorial));
            }
        }

        // ===== Filtros y pestanas =====

        private void SeleccionarSeccion(PestanaViewModel pestana)
        {
            if (_seccionActiva == pestana.Clave)
                return;

            _seccionActiva = pestana.Clave;
            foreach (var item in Secciones)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            Avisar(nameof(EsModoExistencias));
            Avisar(nameof(EsModoHistorial));
        }

        private void SeleccionarFiltroStock(PestanaViewModel pestana)
        {
            if (_filtroStock == pestana.Clave)
                return;

            _filtroStock = pestana.Clave;
            foreach (var item in FiltrosStock)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            AplicarFiltroExistencias();
        }

        private void QuitarFiltros()
        {
            _textoBusqueda = string.Empty;
            _filtroStock = "todos";
            foreach (var item in FiltrosStock)
                item.FijarSeleccionada(item.Clave == "todos");

            Avisar(nameof(TextoBusqueda));
            Avisar(nameof(MostrarPlaceholderBusqueda));
            AplicarFiltroExistencias();
        }

        private void QuitarFiltrosHistorial()
        {
            _cargandoFiltros = true;
            _filtroProductoHistorialSeleccionado = FiltrosProductoHistorial.FirstOrDefault();
            _filtroTipoHistorialSeleccionado = FiltrosTipoHistorial.FirstOrDefault();
            _cargandoFiltros = false;

            Avisar(nameof(FiltroProductoHistorialSeleccionado));
            Avisar(nameof(FiltroTipoHistorialSeleccionado));
            Avisar(nameof(FiltroHistorialActivo));
            _ = CargarHistorialAsync();
        }

        // ===== Formulario de movimiento =====

        private void AbrirFormulario(int? productoId)
        {
            if (_todosLosItems.Count == 0)
            {
                Dialogo.Error(
                    "No hay productos activos",
                    "Crea un producto en el módulo Productos antes de mover su stock.",
                    string.Empty);
                return;
            }

            LimpiarErrorFormulario();
            CantidadTexto = string.Empty;
            Motivo = string.Empty;

            foreach (var tipo in TiposMovimiento)
                tipo.FijarSeleccionada(ReferenceEquals(tipo, TiposMovimiento[0]));
            _tipoSeleccionado = TiposMovimiento[0];
            AvisarTipoSeleccionado();

            OpcionComboViewModel? opcion = productoId.HasValue
                ? ProductosFormulario.FirstOrDefault(o => o.Id == productoId.Value)
                : null;
            FijarProductoSeleccionado(opcion);

            _formularioVisible = true;
            Avisar(nameof(FormularioVisible));
        }

        private void CerrarFormulario()
        {
            if (!_formularioVisible)
                return;

            _formularioVisible = false;
            Avisar(nameof(FormularioVisible));
        }

        private void FijarProductoSeleccionado(OpcionComboViewModel? valor)
        {
            _productoSeleccionado = valor;
            Avisar(nameof(ProductoSeleccionado));
            Avisar(nameof(MostrarPlaceholderProducto));
            Avisar(nameof(HayProductoSeleccionado));
            Avisar(nameof(StockActualSeleccionadoTexto));
        }

        private void SeleccionarTipoMovimiento(PestanaViewModel pestana)
        {
            if (ReferenceEquals(_tipoSeleccionado, pestana))
                return;

            _tipoSeleccionado = pestana;
            foreach (var item in TiposMovimiento)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            AvisarTipoSeleccionado();
        }

        private void AvisarTipoSeleccionado()
        {
            Avisar(nameof(EsTipoEntrada));
            Avisar(nameof(EsTipoSalida));
            Avisar(nameof(EsTipoAjuste));
            Avisar(nameof(EtiquetaCantidad));
            Avisar(nameof(AyudaTipoMovimiento));
        }

        private async Task GuardarMovimientoAsync()
        {
            LimpiarErrorFormulario();

            if (_productoSeleccionado is null || !_productosPorId.TryGetValue(_productoSeleccionado.Id, out var producto))
            {
                MostrarErrorFormulario("Selecciona un producto.", nameof(ErrorProducto));
                return;
            }

            decimal? valor = Formato.ParsearMonto(_cantidadTexto);
            if (valor is null)
            {
                MostrarErrorFormulario(EsTipoAjuste
                    ? "Escribe el nuevo stock (por ejemplo 5 o 5.5)."
                    : "Escribe una cantidad válida (por ejemplo 3 o 1.5).", nameof(ErrorCantidad));
                return;
            }

            decimal cantidad = valor.Value;
            if (!EsTipoAjuste && cantidad <= 0)
            {
                MostrarErrorFormulario("La cantidad debe ser mayor a cero.", nameof(ErrorCantidad));
                return;
            }
            if (EsTipoAjuste && cantidad < 0)
            {
                MostrarErrorFormulario("El stock no puede ser negativo.", nameof(ErrorCantidad));
                return;
            }

            string? motivo = string.IsNullOrWhiteSpace(_motivo) ? null : _motivo.Trim();
            string nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "el producto" : producto.Nombre.Trim();
            string unidad = UnidadSufijo(producto);
            decimal stockAnterior = producto.StockActual;
            decimal nuevoStock;
            string titulo;
            string mensaje;

            try
            {
                if (EsTipoEntrada)
                {
                    await _inventarioService.RegistrarEntradaAsync(producto.Id, cantidad, motivo);
                    nuevoStock = stockAnterior + cantidad;
                    titulo = "Entrada registrada";
                    mensaje = $"Se sumaron {Formato.Cantidad(cantidad)}{unidad} a «{nombre}».";
                }
                else if (EsTipoSalida)
                {
                    await _inventarioService.RegistrarSalidaAsync(producto.Id, cantidad, motivo);
                    nuevoStock = stockAnterior - cantidad;
                    titulo = "Salida registrada";
                    mensaje = $"Se restaron {Formato.Cantidad(cantidad)}{unidad} de «{nombre}».";
                }
                else
                {
                    await _inventarioService.AjustarStockAsync(producto.Id, cantidad, motivo);
                    nuevoStock = cantidad;
                    titulo = "Stock ajustado";
                    mensaje = $"«{nombre}» ahora tiene {Formato.Cantidad(cantidad)}{unidad} en stock.";
                }
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException or StockInsuficienteException)
            {
                MostrarErrorFormulario(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorFormulario("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            CerrarFormulario();
            try
            {
                await RefrescarAsync();
            }
            catch
            {
                // El movimiento ya quedó guardado; se refleja al volver a abrir el módulo.
            }

            Dialogo.Exito(titulo, mensaje, $"Stock actual: {Formato.Cantidad(nuevoStock)}{unidad}.");
        }

        private static string UnidadSufijo(Producto producto)
        {
            return string.IsNullOrWhiteSpace(producto.UnidadMedida)
                ? string.Empty
                : " " + producto.UnidadMedida.Trim();
        }

        private void MostrarErrorFormulario(string mensaje, string? campo = null)
        {
            _errorProducto = campo == nameof(ErrorProducto);
            _errorCantidad = campo == nameof(ErrorCantidad);
            _errorFormulario = mensaje;
            _tieneErrorFormulario = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorFormulario));
            Avisar(nameof(TieneErrorFormulario));
            Avisar(nameof(ErrorProducto));
            Avisar(nameof(ErrorCantidad));
        }

        private void LimpiarErrorFormulario() => MostrarErrorFormulario(string.Empty);
    }
}
