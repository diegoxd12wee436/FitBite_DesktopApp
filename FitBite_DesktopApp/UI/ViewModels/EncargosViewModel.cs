using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Logica de la pantalla Encargos: lista por estado, alta, edicion, entrega y cancelacion.
    public sealed class EncargosViewModel : ObservableObject
    {
        private readonly EncargoService _encargoService;
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly List<EncargoItemViewModel> _todos = new();

        private string _simboloMoneda = "$";
        private bool _inicializado;
        private FiltroEncargoViewModel _filtroSeleccionado;
        private int _pendientes;
        private string _resumenEncargos = "Cargando...";

        // Formulario de nuevo encargo o edicion
        private bool _formularioVisible;
        private string _formularioTitulo = "Nuevo encargo";
        private int? _idEnEdicion;
        private DateOnly _fechaPedidoEdicion = DateOnly.FromDateTime(DateTime.Now);
        private string _cliente = string.Empty;
        private string _telefono = string.Empty;
        private string _descripcion = string.Empty;
        private string _cantidadTexto = "1";
        private string _precioTexto = string.Empty;
        private string _fechaEntregaTexto = string.Empty;
        private string _notas = string.Empty;
        private string _errorFormulario = string.Empty;
        private bool _tieneErrorFormulario;
        private bool _errorCliente;
        private bool _errorDescripcion;
        private bool _errorCantidad;
        private bool _errorPrecio;
        private bool _errorFechaEntrega;

        // Dialogo de exito, error o confirmacion
        private bool _dialogoVisible;
        private TipoDialogo _dialogoTipo;
        private string _dialogoTitulo = string.Empty;
        private string _dialogoMensaje = string.Empty;
        private string _dialogoDetalle = string.Empty;
        private string _dialogoTextoPrimario = "Entendido";
        private Func<Task>? _dialogoAccionPrimaria;

        public EncargosViewModel(EncargoService encargoService, ConfiguracionNegocioService configuracionService)
        {
            _encargoService = encargoService;
            _configuracionService = configuracionService;

            Filtros.Add(new FiltroEncargoViewModel(EstadoEncargo.Pendiente, "Pendientes"));
            Filtros.Add(new FiltroEncargoViewModel(EstadoEncargo.Entregado, "Entregados"));
            Filtros.Add(new FiltroEncargoViewModel(EstadoEncargo.Cancelado, "Cancelados"));
            Filtros.Add(new FiltroEncargoViewModel(null, "Todos"));
            _filtroSeleccionado = Filtros[0];
            _filtroSeleccionado.FijarSeleccionada(true);

            SeleccionarFiltroCommand = new RelayCommand(p =>
            {
                if (p is FiltroEncargoViewModel filtro)
                    SeleccionarFiltro(filtro);
            });
            NuevoEncargoCommand = new RelayCommand(_ => AbrirFormularioNuevo());
            EditarEncargoCommand = new RelayCommand(p =>
            {
                if (p is EncargoItemViewModel item && item.EsPendiente)
                    AbrirFormularioEdicion(item);
            });
            PedirEntregaCommand = new RelayCommand(p =>
            {
                if (p is EncargoItemViewModel item)
                    PedirEntrega(item);
            });
            PedirCancelacionCommand = new RelayCommand(p =>
            {
                if (p is EncargoItemViewModel item)
                    PedirCancelacion(item);
            });
            GuardarEncargoCommand = new AsyncRelayCommand(_ => GuardarFormularioAsync());
            CerrarFormularioCommand = new RelayCommand(_ => CerrarFormulario());
            DialogoPrimarioCommand = new AsyncRelayCommand(_ => EjecutarDialogoPrimarioAsync());
            DialogoSecundarioCommand = new RelayCommand(_ => CerrarDialogo());
        }

        public ObservableCollection<EncargoItemViewModel> Encargos { get; } = new();
        public ObservableCollection<FiltroEncargoViewModel> Filtros { get; } = new();

        public RelayCommand SeleccionarFiltroCommand { get; }
        public RelayCommand NuevoEncargoCommand { get; }
        public RelayCommand EditarEncargoCommand { get; }
        public RelayCommand PedirEntregaCommand { get; }
        public RelayCommand PedirCancelacionCommand { get; }
        public AsyncRelayCommand GuardarEncargoCommand { get; }
        public RelayCommand CerrarFormularioCommand { get; }
        public AsyncRelayCommand DialogoPrimarioCommand { get; }
        public RelayCommand DialogoSecundarioCommand { get; }

        public int Pendientes => _pendientes;
        public string ResumenEncargos => _resumenEncargos;
        public string ResumenEstado => _resumenEncargos;

        public bool ListaVacia => Encargos.Count == 0;
        public bool HayEncargos => !ListaVacia;

        public string TituloVacio
        {
            get
            {
                if (_todos.Count == 0)
                    return "Aún no hay encargos";

                return _filtroSeleccionado.Estado switch
                {
                    EstadoEncargo.Pendiente => "No hay encargos pendientes",
                    EstadoEncargo.Entregado => "No hay encargos entregados",
                    EstadoEncargo.Cancelado => "No hay encargos cancelados",
                    _ => "No hay encargos"
                };
            }
        }

        public string MensajeVacio
        {
            get
            {
                if (_todos.Count == 0)
                    return "Registra pedidos especiales de tus clientes. No descuentan stock y al entregarlos se registra el ingreso.";

                return _filtroSeleccionado.Estado switch
                {
                    EstadoEncargo.Pendiente => "Cuando registres un encargo nuevo aparecerá aquí hasta que lo entregues o lo canceles.",
                    EstadoEncargo.Entregado => "Los encargos entregados quedan aquí como historial, junto con su ingreso en Finanzas.",
                    EstadoEncargo.Cancelado => "Aquí verás los encargos que se cancelaron.",
                    _ => "Prueba con otro filtro."
                };
            }
        }

        // Formulario
        public bool FormularioVisible
        {
            get => _formularioVisible;
            private set => PonSiCambia(ref _formularioVisible, value);
        }

        public string FormularioTitulo => _formularioTitulo;

        public string Cliente
        {
            get => _cliente;
            set => PonSiCambia(ref _cliente, value ?? string.Empty);
        }

        public string Telefono
        {
            get => _telefono;
            set => PonSiCambia(ref _telefono, value ?? string.Empty);
        }

        public string Descripcion
        {
            get => _descripcion;
            set => PonSiCambia(ref _descripcion, value ?? string.Empty);
        }

        public string CantidadTexto
        {
            get => _cantidadTexto;
            set
            {
                string original = value ?? string.Empty;
                string limpio = Formato.LimpiarNumero(original);
                if (_cantidadTexto != limpio)
                {
                    _cantidadTexto = limpio;
                    Avisar();
                }
                else if (original != limpio)
                {
                    Avisar();
                }
            }
        }

        public string PrecioTexto
        {
            get => _precioTexto;
            set
            {
                string original = value ?? string.Empty;
                string limpio = Formato.LimpiarNumero(original);
                if (_precioTexto != limpio)
                {
                    _precioTexto = limpio;
                    Avisar();
                }
                else if (original != limpio)
                {
                    Avisar();
                }
            }
        }

        public string FechaEntregaTexto
        {
            get => _fechaEntregaTexto;
            set
            {
                string original = value ?? string.Empty;
                string limpio = LimpiarFecha(original);
                if (_fechaEntregaTexto != limpio)
                {
                    _fechaEntregaTexto = limpio;
                    Avisar();
                }
                else if (original != limpio)
                {
                    Avisar();
                }
            }
        }

        public string Notas
        {
            get => _notas;
            set => PonSiCambia(ref _notas, value ?? string.Empty);
        }

        public string ErrorFormulario => _errorFormulario;
        public bool TieneErrorFormulario => _tieneErrorFormulario;
        public bool ErrorCliente => _errorCliente;
        public bool ErrorDescripcion => _errorDescripcion;
        public bool ErrorCantidad => _errorCantidad;
        public bool ErrorPrecio => _errorPrecio;
        public bool ErrorFechaEntrega => _errorFechaEntrega;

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

                await RecargarDatosAsync();
                _inicializado = true;
            }
            catch
            {
                // Si la carga inicial falla, se vuelve a intentar al abrir el modulo.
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
                        "No se pudieron cargar los encargos",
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
                MostrarDialogoError(
                    "No se pudieron cargar los encargos",
                    "Revisa la base de datos e inténtalo de nuevo.",
                    string.Empty);
            }
        }

        private async Task RecargarDatosAsync()
        {
            var encargos = await _encargoService.ObtenerTodosAsync();

            _todos.Clear();
            foreach (var encargo in encargos)
                _todos.Add(new EncargoItemViewModel(encargo, _simboloMoneda));

            AplicarFiltro();
            ActualizarResumen();
        }

        private void SeleccionarFiltro(FiltroEncargoViewModel filtro)
        {
            _filtroSeleccionado = filtro;
            foreach (var item in Filtros)
                item.FijarSeleccionada(ReferenceEquals(item, filtro));

            AplicarFiltro();
        }

        private void AplicarFiltro()
        {
            var estado = _filtroSeleccionado.Estado;
            IEnumerable<EncargoItemViewModel> consulta = _todos;
            if (estado.HasValue)
                consulta = consulta.Where(e => e.Estado == estado.Value);

            List<EncargoItemViewModel> ordenados;
            if (estado == EstadoEncargo.Pendiente || !estado.HasValue)
            {
                ordenados = consulta
                    .OrderBy(e => e.EsPendiente ? 0 : e.EsEntregado ? 1 : 2)
                    .ThenBy(e => e.FechaEntrega ?? DateOnly.MaxValue)
                    .ThenByDescending(e => e.Id)
                    .ToList();
            }
            else
            {
                ordenados = consulta
                    .OrderByDescending(e => e.FechaEntrega ?? e.FechaPedido)
                    .ThenByDescending(e => e.Id)
                    .ToList();
            }

            Encargos.Clear();
            foreach (var item in ordenados)
                Encargos.Add(item);

            Avisar(nameof(ListaVacia));
            Avisar(nameof(HayEncargos));
            Avisar(nameof(TituloVacio));
            Avisar(nameof(MensajeVacio));
        }

        private void ActualizarResumen()
        {
            int pendientes = _todos.Count(e => e.EsPendiente);
            decimal porCobrar = _todos.Where(e => e.EsPendiente && e.PrecioTotal > 0).Sum(e => e.PrecioTotal);
            _pendientes = pendientes;

            if (_todos.Count == 0)
            {
                _resumenEncargos = "Sin encargos registrados";
            }
            else if (pendientes == 0)
            {
                int entregados = _todos.Count(e => e.EsEntregado);
                int cancelados = _todos.Count(e => e.EsCancelado);
                var partes = new List<string>();
                if (entregados > 0)
                    partes.Add(entregados == 1 ? "1 entregado" : $"{entregados} entregados");
                if (cancelados > 0)
                    partes.Add(cancelados == 1 ? "1 cancelado" : $"{cancelados} cancelados");
                _resumenEncargos = string.Join(" · ", partes);
            }
            else
            {
                string textoPendientes = pendientes == 1 ? "1 pendiente" : $"{pendientes} pendientes";
                string textoCobro = porCobrar > 0
                    ? $"{Formato.Moneda(porCobrar, _simboloMoneda)} por cobrar"
                    : "sin cobro";
                _resumenEncargos = $"{textoPendientes} · {textoCobro}";
            }

            Avisar(nameof(Pendientes));
            Avisar(nameof(ResumenEncargos));
            Avisar(nameof(ResumenEstado));
        }

        private void AbrirFormularioNuevo()
        {
            _idEnEdicion = null;
            _fechaPedidoEdicion = DateOnly.FromDateTime(DateTime.Now);
            _formularioTitulo = "Nuevo encargo";
            Cliente = string.Empty;
            Telefono = string.Empty;
            Descripcion = string.Empty;
            CantidadTexto = "1";
            PrecioTexto = string.Empty;
            FechaEntregaTexto = string.Empty;
            Notas = string.Empty;
            LimpiarErrorFormulario();

            Avisar(nameof(FormularioTitulo));
            FormularioVisible = true;
        }

        private void AbrirFormularioEdicion(EncargoItemViewModel item)
        {
            _idEnEdicion = item.Id;
            _fechaPedidoEdicion = item.FechaPedido;
            _formularioTitulo = "Editar encargo";
            Cliente = item.Cliente;
            Telefono = item.Telefono ?? string.Empty;
            Descripcion = item.Descripcion;
            CantidadTexto = item.Cantidad.ToString("0.##", CultureInfo.InvariantCulture);
            PrecioTexto = item.PrecioTotal > 0
                ? item.PrecioTotal.ToString("0.##", CultureInfo.InvariantCulture)
                : string.Empty;
            FechaEntregaTexto = item.FechaEntrega.HasValue
                ? item.FechaEntrega.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : string.Empty;
            Notas = item.Notas ?? string.Empty;
            LimpiarErrorFormulario();

            Avisar(nameof(FormularioTitulo));
            FormularioVisible = true;
        }

        public void CerrarFormulario()
        {
            if (!_formularioVisible)
                return;

            FormularioVisible = false;
            _idEnEdicion = null;
            LimpiarErrorFormulario();
        }

        private async Task GuardarFormularioAsync()
        {
            if (!_formularioVisible)
                return;

            if (!ValidarFormulario(out string cliente, out string? telefono, out string descripcion,
                    out decimal cantidad, out decimal precio, out DateOnly? fechaEntrega, out string? notas))
            {
                return;
            }

            bool eraEdicion = _idEnEdicion.HasValue;
            try
            {
                if (_idEnEdicion.HasValue)
                {
                    var encargo = new Encargo
                    {
                        Id = _idEnEdicion.Value,
                        Cliente = cliente,
                        Telefono = telefono,
                        Descripcion = descripcion,
                        Cantidad = cantidad,
                        PrecioTotal = precio,
                        FechaPedido = _fechaPedidoEdicion,
                        FechaEntrega = fechaEntrega,
                        Notas = notas
                    };
                    await _encargoService.ModificarAsync(encargo);
                }
                else
                {
                    var encargo = new Encargo
                    {
                        Cliente = cliente,
                        Telefono = telefono,
                        Descripcion = descripcion,
                        Cantidad = cantidad,
                        PrecioTotal = precio,
                        FechaPedido = DateOnly.FromDateTime(DateTime.Now),
                        FechaEntrega = fechaEntrega,
                        Notas = notas
                    };
                    await _encargoService.AgregarAsync(encargo);
                }
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorFormulario(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorFormulario("No se pudo guardar el encargo. Inténtalo de nuevo.");
                return;
            }

            CerrarFormulario();
            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // El encargo ya quedo guardado; se refresca al volver a abrir el modulo.
            }

            if (eraEdicion)
                MostrarDialogoExito("Encargo actualizado", "Los cambios se guardaron correctamente.", string.Empty);
            else
                MostrarDialogoExito("Encargo guardado", "El encargo quedó registrado como pendiente.",
                    "No descuenta stock. Al entregarlo se registrará el ingreso en Finanzas.");
        }

        private bool ValidarFormulario(out string cliente, out string? telefono, out string descripcion,
            out decimal cantidad, out decimal precio, out DateOnly? fechaEntrega, out string? notas)
        {
            cliente = Cliente.Trim();
            telefono = string.IsNullOrWhiteSpace(Telefono) ? null : Telefono.Trim();
            descripcion = Descripcion.Trim();
            notas = string.IsNullOrWhiteSpace(Notas) ? null : Notas.Trim();
            cantidad = 0;
            precio = 0;
            fechaEntrega = null;

            LimpiarErrorFormulario();

            if (cliente.Length == 0)
            {
                MostrarErrorFormulario("Escribe el nombre del cliente.", nameof(ErrorCliente));
                return false;
            }

            if (descripcion.Length == 0)
            {
                MostrarErrorFormulario("Escribe qué se encargó.", nameof(ErrorDescripcion));
                return false;
            }

            decimal? cantidadIngresada = Formato.ParsearMonto(CantidadTexto);
            if (!cantidadIngresada.HasValue || cantidadIngresada.Value <= 0)
            {
                MostrarErrorFormulario("La cantidad debe ser mayor a cero.", nameof(ErrorCantidad));
                return false;
            }
            cantidad = cantidadIngresada.Value;

            if (!string.IsNullOrWhiteSpace(PrecioTexto))
            {
                decimal? precioIngresado = Formato.ParsearMonto(PrecioTexto);
                if (!precioIngresado.HasValue || precioIngresado.Value < 0)
                {
                    MostrarErrorFormulario("Revisa el precio total.", nameof(ErrorPrecio));
                    return false;
                }
                precio = precioIngresado.Value;
            }

            if (!string.IsNullOrWhiteSpace(FechaEntregaTexto))
            {
                if (!TryParseFecha(FechaEntregaTexto, out DateOnly fecha))
                {
                    MostrarErrorFormulario("Escribe la fecha de entrega como dd/mm/aaaa o déjala vacía.", nameof(ErrorFechaEntrega));
                    return false;
                }

                if (fecha < _fechaPedidoEdicion)
                {
                    MostrarErrorFormulario("La fecha de entrega no puede ser anterior a la fecha del pedido.", nameof(ErrorFechaEntrega));
                    return false;
                }
                fechaEntrega = fecha;
            }

            return true;
        }

        private static bool TryParseFecha(string texto, out DateOnly fecha)
        {
            fecha = default;
            string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd" };
            if (!DateTime.TryParseExact(texto, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime valor)
                && !DateTime.TryParse(texto, Formato.Cultura, DateTimeStyles.None, out valor))
            {
                return false;
            }

            fecha = DateOnly.FromDateTime(valor);
            return true;
        }

        private static string LimpiarFecha(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            var sb = new StringBuilder(10);
            foreach (char c in texto)
            {
                if (char.IsDigit(c) || c == '/' || c == '-')
                    sb.Append(c);
                if (sb.Length >= 10)
                    break;
            }
            return sb.ToString();
        }

        private void MostrarErrorFormulario(string mensaje, string? campo = null)
        {
            _errorCliente = campo == nameof(ErrorCliente);
            _errorDescripcion = campo == nameof(ErrorDescripcion);
            _errorCantidad = campo == nameof(ErrorCantidad);
            _errorPrecio = campo == nameof(ErrorPrecio);
            _errorFechaEntrega = campo == nameof(ErrorFechaEntrega);
            _errorFormulario = mensaje;
            _tieneErrorFormulario = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorFormulario));
            Avisar(nameof(TieneErrorFormulario));
            Avisar(nameof(ErrorCliente));
            Avisar(nameof(ErrorDescripcion));
            Avisar(nameof(ErrorCantidad));
            Avisar(nameof(ErrorPrecio));
            Avisar(nameof(ErrorFechaEntrega));
        }

        private void LimpiarErrorFormulario() => MostrarErrorFormulario(string.Empty);

        private void PedirEntrega(EncargoItemViewModel item)
        {
            string detalle = item.PrecioTotal > 0
                ? $"Se marcará como entregado hoy y se registrará un ingreso de {item.PrecioTotalTexto} en Finanzas."
                : "Se marcará como entregado hoy. No tiene precio, así que no se registrará ingreso.";
            MostrarConfirmacionPrimaria(
                $"Entregar encargo de {item.Cliente}",
                $"¿Confirmas que el encargo \"{item.Descripcion}\" ya se entregó?",
                detalle,
                "Sí, entregar",
                () => EntregarAsync(item));
        }

        private async Task EntregarAsync(EncargoItemViewModel item)
        {
            try
            {
                await _encargoService.EntregarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo entregar el encargo", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo entregar el encargo", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // La entrega ya quedo guardada; se refresca al volver a abrir el modulo.
            }

            string detalle = item.PrecioTotal > 0
                ? $"Se registró un ingreso de {item.PrecioTotalTexto} en Finanzas."
                : "No se registró ingreso porque el encargo no tiene precio.";
            MostrarDialogoExito("Encargo entregado", $"El encargo de {item.Cliente} quedó como entregado.", detalle);
        }

        private void PedirCancelacion(EncargoItemViewModel item)
        {
            MostrarConfirmacion(
                $"Cancelar encargo de {item.Cliente}",
                "¿Seguro que quieres cancelar este encargo? Esta acción no se puede deshacer.",
                "El encargo quedará como cancelado y no se registrará ningún ingreso.",
                "Sí, cancelar",
                () => CancelarAsync(item));
        }

        private async Task CancelarAsync(EncargoItemViewModel item)
        {
            try
            {
                await _encargoService.CancelarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarDialogoError("No se pudo cancelar el encargo", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                MostrarDialogoError("No se pudo cancelar el encargo", "Ocurrió un error inesperado. Inténtalo de nuevo.", string.Empty);
                return;
            }

            try
            {
                await RecargarDatosAsync();
            }
            catch
            {
                // La cancelacion ya quedo guardada; se refresca al volver a abrir el modulo.
            }

            MostrarDialogoExito("Encargo cancelado", $"El encargo de {item.Cliente} quedó como cancelado.",
                "No se registró ningún ingreso.");
        }

        private void MostrarDialogoExito(string titulo, string mensaje, string detalle) =>
            AbrirDialogo(TipoDialogo.Exito, titulo, mensaje, detalle, "Entendido");

        private void MostrarDialogoError(string titulo, string mensaje, string detalle) =>
            AbrirDialogo(TipoDialogo.Error, titulo, mensaje, detalle, "Entendido");

        private void MostrarConfirmacion(string titulo, string mensaje, string detalle, string textoPrimario, Func<Task> accion) =>
            AbrirDialogo(TipoDialogo.Confirmacion, titulo, mensaje, detalle, textoPrimario, accion);

        private void MostrarConfirmacionPrimaria(string titulo, string mensaje, string detalle, string textoPrimario, Func<Task> accion) =>
            AbrirDialogo(TipoDialogo.ConfirmacionPrimaria, titulo, mensaje, detalle, textoPrimario, accion);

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
