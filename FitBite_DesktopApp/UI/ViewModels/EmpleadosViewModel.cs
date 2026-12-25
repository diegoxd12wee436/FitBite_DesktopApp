using System.Collections.ObjectModel;
using System.Globalization;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un empleado en la lista lateral de Empleados.
    public sealed class EmpleadoItemViewModel
    {
        public EmpleadoItemViewModel(Empleado empleado)
        {
            Id = empleado.Id;
            Nombre = string.IsNullOrWhiteSpace(empleado.Nombre) ? "Sin nombre" : empleado.Nombre.Trim();
            Puesto = string.IsNullOrWhiteSpace(empleado.Puesto) ? null : empleado.Puesto.Trim();
            Telefono = string.IsNullOrWhiteSpace(empleado.Telefono) ? null : empleado.Telefono.Trim();
            Activo = empleado.Activo;
            Inicial = Nombre.Length > 0 ? Nombre[..1].ToUpperInvariant() : "?";

            if (Puesto != null && Telefono != null)
                PuestoTelefonoTexto = $"{Puesto} · {Telefono}";
            else if (Puesto != null)
                PuestoTelefonoTexto = Puesto;
            else if (Telefono != null)
                PuestoTelefonoTexto = Telefono;
            else
                PuestoTelefonoTexto = "Sin puesto ni teléfono";
        }

        public int Id { get; }
        public string Nombre { get; }
        public string? Puesto { get; }
        public string? Telefono { get; }
        public bool Activo { get; }
        public string Inicial { get; }
        public string PuestoTelefonoTexto { get; }
        public bool EsActivo => Activo;
        public bool EsInactivo => !Activo;
        public string EstadoTexto => Activo ? "Activo" : "Inactivo";
        public string NombreAccesible => $"{Nombre}, {(Activo ? "activo" : "inactivo")}";
        public string NombreEditarAccesible => $"Editar empleado {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar empleado {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar empleado {Nombre}";

        // Nombre legible para lectores de pantalla en la lista.
        public override string ToString() => NombreAccesible;
    }

    // Un registro de asistencia listo para el historial.
    public sealed class AsistenciaItemViewModel
    {
        public AsistenciaItemViewModel(AsistenciaEmpleado asistencia)
        {
            Id = asistencia.Id;
            Fecha = asistencia.Fecha;
            FechaTexto = Formato.FechaCorta(asistencia.Fecha);
            EntradaTexto = asistencia.HoraEntrada.HasValue
                ? asistencia.HoraEntrada.Value.ToString("HH:mm", CultureInfo.InvariantCulture)
                : "Sin entrada";
            SalidaTexto = asistencia.HoraSalida.HasValue
                ? asistencia.HoraSalida.Value.ToString("HH:mm", CultureInfo.InvariantCulture)
                : "Pendiente";
            SinSalida = !asistencia.HoraSalida.HasValue;

            if (asistencia.HoraEntrada.HasValue && asistencia.HoraSalida.HasValue)
            {
                TimeSpan duracion = asistencia.HoraSalida.Value.ToTimeSpan() - asistencia.HoraEntrada.Value.ToTimeSpan();
                if (duracion < TimeSpan.Zero)
                    duracion = TimeSpan.Zero;

                int horas = (int)duracion.TotalHours;
                int minutos = duracion.Minutes;
                HorasTexto = horas > 0 ? $"{horas} h {minutos:00} min" : $"{minutos} min";
            }
            else
            {
                HorasTexto = "-";
            }
        }

        public int Id { get; }
        public DateOnly Fecha { get; }
        public string FechaTexto { get; }
        public string EntradaTexto { get; }
        public string SalidaTexto { get; }
        public bool SinSalida { get; }
        public string HorasTexto { get; }
    }

    // Un pago a empleado listo para el historial.
    public sealed class PagoEmpleadoItemViewModel
    {
        public PagoEmpleadoItemViewModel(PagoEmpleado pago, string simboloMoneda)
        {
            Id = pago.Id;
            FechaTexto = Formato.FechaCorta(pago.Fecha);
            Descripcion = string.IsNullOrWhiteSpace(pago.Descripcion) ? string.Empty : pago.Descripcion.Trim();
            MontoTexto = Formato.Moneda(pago.Monto, simboloMoneda);
        }

        public int Id { get; }
        public string FechaTexto { get; }
        public string Descripcion { get; }
        public bool TieneDescripcion => Descripcion.Length > 0;
        public string DescripcionTexto => TieneDescripcion ? Descripcion : "Sin descripción";
        public string MontoTexto { get; }
        public string NombreAccesible => $"Pago de {MontoTexto} el {FechaTexto}";
    }

    // Pantalla Empleados: personal, asistencia del dia e historial de pagos.
    public sealed class EmpleadosViewModel : ObservableObject
    {
        private readonly EmpleadoService _empleadoService;
        private readonly AsistenciaService _asistenciaService;
        private readonly PagoEmpleadoService _pagoEmpleadoService;
        private readonly ConfiguracionNegocioService _configuracionService;

        private readonly List<Empleado> _todos = new();
        private string _simboloMoneda = "$";
        private bool _inicializado;
        private bool _cargando = true;
        private bool _incluirInactivos;
        private bool _diferirDetalle;
        private EmpleadoItemViewModel? _empleadoSeleccionado;
        private string _seccionEmpleado = "asistencia";
        private int _versionDetalle;
        private AsistenciaEmpleado? _asistenciaHoy;
        private bool _cargandoDetalle;
        private string _resumenEmpleados = "Cargando...";
        private string _resumenAsistencia = string.Empty;
        private string _resumenPagos = string.Empty;

        // Formulario de empleado
        private bool _formularioVisible;
        private int? _idEnEdicion;
        private string _formularioTitulo = "Nuevo empleado";
        private string _formularioSubtitulo = string.Empty;
        private string _nombreEmpleado = string.Empty;
        private string _puestoEmpleado = string.Empty;
        private string _telefonoEmpleado = string.Empty;
        private string _errorFormulario = string.Empty;
        private bool _tieneErrorFormulario;
        private bool _errorNombreEmpleado;

        // Formulario de pago
        private bool _pagoVisible;
        private string _pagoSubtitulo = string.Empty;
        private string _pagoMontoTexto = string.Empty;
        private string _pagoFechaTexto = string.Empty;
        private string _pagoDescripcion = string.Empty;
        private string _errorPago = string.Empty;
        private bool _tieneErrorPago;
        private bool _errorMontoPago;
        private bool _errorFechaPago;

        public EmpleadosViewModel(
            EmpleadoService empleadoService,
            AsistenciaService asistenciaService,
            PagoEmpleadoService pagoEmpleadoService,
            ConfiguracionNegocioService configuracionService)
        {
            _empleadoService = empleadoService;
            _asistenciaService = asistenciaService;
            _pagoEmpleadoService = pagoEmpleadoService;
            _configuracionService = configuracionService;

            Secciones.Add(new PestanaViewModel("asistencia", "Asistencia"));
            Secciones.Add(new PestanaViewModel("pagos", "Pagos"));
            Secciones[0].FijarSeleccionada(true);

            MostrarInactivosCommand = new RelayCommand(_ => IncluirInactivos = true);
            SeleccionarSeccionCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarSeccion(pestana);
            });
            NuevoEmpleadoCommand = new RelayCommand(_ => AbrirFormularioNuevo());
            EditarEmpleadoCommand = new RelayCommand(p =>
            {
                if (p is EmpleadoItemViewModel item)
                    AbrirFormularioEdicion(item);
            });
            GuardarEmpleadoCommand = new AsyncRelayCommand(_ => GuardarEmpleadoAsync());
            CerrarFormularioCommand = new RelayCommand(_ => CerrarFormulario());
            PedirDesactivarEmpleadoCommand = new RelayCommand(p =>
            {
                if (p is EmpleadoItemViewModel item && item.Activo)
                    PedirDesactivarEmpleado(item);
            });
            ReactivarEmpleadoCommand = new AsyncRelayCommand(p =>
                p is EmpleadoItemViewModel item ? ReactivarEmpleadoAsync(item) : Task.CompletedTask);
            RegistrarEntradaCommand = new AsyncRelayCommand(_ => RegistrarEntradaAsync());
            RegistrarSalidaCommand = new AsyncRelayCommand(_ => RegistrarSalidaAsync());
            AbrirPagoCommand = new RelayCommand(_ => AbrirPago());
            CerrarPagoCommand = new RelayCommand(_ => CerrarPago());
            GuardarPagoCommand = new AsyncRelayCommand(_ => GuardarPagoAsync());
        }

        public ObservableCollection<EmpleadoItemViewModel> Empleados { get; } = new();
        public ObservableCollection<AsistenciaItemViewModel> Asistencias { get; } = new();
        public ObservableCollection<PagoEmpleadoItemViewModel> Pagos { get; } = new();
        public ObservableCollection<PestanaViewModel> Secciones { get; } = new();

        public RelayCommand MostrarInactivosCommand { get; }
        public RelayCommand SeleccionarSeccionCommand { get; }
        public RelayCommand NuevoEmpleadoCommand { get; }
        public RelayCommand EditarEmpleadoCommand { get; }
        public AsyncRelayCommand GuardarEmpleadoCommand { get; }
        public RelayCommand CerrarFormularioCommand { get; }
        public RelayCommand PedirDesactivarEmpleadoCommand { get; }
        public AsyncRelayCommand ReactivarEmpleadoCommand { get; }
        public AsyncRelayCommand RegistrarEntradaCommand { get; }
        public AsyncRelayCommand RegistrarSalidaCommand { get; }
        public RelayCommand AbrirPagoCommand { get; }
        public RelayCommand CerrarPagoCommand { get; }
        public AsyncRelayCommand GuardarPagoCommand { get; }

        public DialogoViewModel Dialogo { get; } = new();

        // ===== Lista =====

        public string SimboloMoneda => _simboloMoneda;
        public bool Cargando => _cargando;
        public string ResumenEmpleados => _resumenEmpleados;
        public bool HayEmpleados => Empleados.Count > 0;
        public bool SinEmpleados => !_cargando && Empleados.Count == 0;
        public bool HayInactivosOcultos => !_incluirInactivos && _todos.Any(e => !e.Activo);

        public string TituloVacioEmpleados => _todos.Count == 0
            ? "Aún no hay empleados"
            : "No hay empleados activos";

        public string MensajeVacioEmpleados => _todos.Count == 0
            ? "Agrega a las personas que trabajan contigo para registrar asistencias y pagos."
            : "Marca «Mostrar inactivos» para verlos o agrega un empleado nuevo.";

        public string ResumenEstado
        {
            get
            {
                if (!_inicializado)
                    return "Cargando...";

                int activos = _todos.Count(e => e.Activo);
                if (activos == 0)
                    return _todos.Count == 0 ? "Sin empleados" : "Sin empleados activos";
                return activos == 1 ? "1 empleado activo" : $"{activos} empleados activos";
            }
        }

        public bool IncluirInactivos
        {
            get => _incluirInactivos;
            set
            {
                if (!PonSiCambia(ref _incluirInactivos, value))
                    return;

                ReconstruirListaEmpleados(null);
                _ = CargarDetalleSeleccionadoAsync();
            }
        }

        public EmpleadoItemViewModel? EmpleadoSeleccionado
        {
            get => _empleadoSeleccionado;
            set
            {
                if (ReferenceEquals(_empleadoSeleccionado, value))
                    return;

                _empleadoSeleccionado = value;
                _asistenciaHoy = null;
                Avisar();
                Avisar(nameof(HayEmpleadoSeleccionado));
                Avisar(nameof(SinEmpleadoSeleccionado));
                Avisar(nameof(SinEmpleadoSeleccionadoVisible));
                Avisar(nameof(EmpleadoSeleccionadoEsActivo));
                Avisar(nameof(EmpleadoSeleccionadoEsInactivo));
                Avisar(nameof(PagoSubtitulo));

                if (!_diferirDetalle)
                    _ = CargarDetalleSeleccionadoAsync();
            }
        }

        public bool HayEmpleadoSeleccionado => _empleadoSeleccionado != null;
        public bool SinEmpleadoSeleccionado => _empleadoSeleccionado == null;
        // El mensaje "selecciona un empleado" solo tiene sentido si hay empleados en la lista.
        public bool SinEmpleadoSeleccionadoVisible => _empleadoSeleccionado == null && Empleados.Count > 0;
        public bool EmpleadoSeleccionadoEsActivo => _empleadoSeleccionado?.Activo == true;
        public bool EmpleadoSeleccionadoEsInactivo => _empleadoSeleccionado?.Activo == false;

        // ===== Secciones del detalle =====

        public bool EsSeccionAsistencia => _seccionEmpleado == "asistencia";
        public bool EsSeccionPagos => _seccionEmpleado == "pagos";

        public bool CargandoDetalle => _cargandoDetalle;

        public bool MostrarBotonEntrada =>
            _empleadoSeleccionado is { Activo: true } && _asistenciaHoy == null && !_cargandoDetalle;

        public bool MostrarBotonSalida =>
            _empleadoSeleccionado is { Activo: true } && _asistenciaHoy is { HoraSalida: null } && !_cargandoDetalle;

        public bool AsistenciaHoyCompleta =>
            _empleadoSeleccionado is { Activo: true } && _asistenciaHoy is { HoraSalida: not null } && !_cargandoDetalle;

        public string EstadoHoyTexto
        {
            get
            {
                if (_empleadoSeleccionado == null)
                    return string.Empty;
                if (!_empleadoSeleccionado.Activo)
                    return "Empleado inactivo";
                if (_cargandoDetalle)
                    return "Revisando asistencia de hoy…";
                if (_asistenciaHoy == null)
                    return "Sin entrada hoy";
                if (!_asistenciaHoy.HoraSalida.HasValue)
                    return $"Entrada {_asistenciaHoy.HoraEntrada:HH:mm}";
                return $"Entrada {_asistenciaHoy.HoraEntrada:HH:mm} · Salida {_asistenciaHoy.HoraSalida:HH:mm}";
            }
        }

        public string EstadoHoyDetalle
        {
            get
            {
                if (_empleadoSeleccionado == null)
                    return string.Empty;
                if (!_empleadoSeleccionado.Activo)
                    return "Reactívalo para poder registrar asistencia.";
                if (_cargandoDetalle)
                    return "Un momento…";
                if (_asistenciaHoy == null)
                    return "Marca la entrada cuando llegue.";
                if (!_asistenciaHoy.HoraSalida.HasValue)
                    return "Marca la salida al terminar la jornada.";
                return "Jornada registrada. Mañana podrá marcar una nueva entrada.";
            }
        }

        public bool HayAsistencias => Asistencias.Count > 0;
        public bool SinAsistencias => !_cargandoDetalle && Asistencias.Count == 0;
        public string ResumenAsistencia => _resumenAsistencia;

        public bool HayPagos => Pagos.Count > 0;
        public bool SinPagos => !_cargandoDetalle && Pagos.Count == 0;
        public string ResumenPagos => _resumenPagos;

        // ===== Formulario de empleado =====

        public bool FormularioVisible => _formularioVisible;
        public string FormularioTitulo => _formularioTitulo;
        public string FormularioSubtitulo => _formularioSubtitulo;

        public string NombreEmpleado
        {
            get => _nombreEmpleado;
            set => PonSiCambia(ref _nombreEmpleado, value ?? string.Empty);
        }

        public string PuestoEmpleado
        {
            get => _puestoEmpleado;
            set => PonSiCambia(ref _puestoEmpleado, value ?? string.Empty);
        }

        public string TelefonoEmpleado
        {
            get => _telefonoEmpleado;
            set => PonSiCambia(ref _telefonoEmpleado, value ?? string.Empty);
        }

        public string ErrorFormulario => _errorFormulario;
        public bool TieneErrorFormulario => _tieneErrorFormulario;
        public bool ErrorNombreEmpleado => _errorNombreEmpleado;

        // ===== Formulario de pago =====

        public bool PagoVisible => _pagoVisible;
        public string PagoSubtitulo => _pagoSubtitulo;

        public string PagoMontoTexto
        {
            get => _pagoMontoTexto;
            set
            {
                string limpio = Formato.LimpiarNumero(value);
                if (_pagoMontoTexto == limpio)
                {
                    if (!string.Equals(value, limpio, StringComparison.Ordinal))
                        Avisar();
                    return;
                }

                _pagoMontoTexto = limpio;
                Avisar();
            }
        }

        public string PagoFechaTexto
        {
            get => _pagoFechaTexto;
            set
            {
                string limpio = Formato.LimpiarFecha(value);
                if (_pagoFechaTexto == limpio)
                {
                    if (!string.Equals(value, limpio, StringComparison.Ordinal))
                        Avisar();
                    return;
                }

                _pagoFechaTexto = limpio;
                Avisar();
            }
        }

        public string PagoDescripcion
        {
            get => _pagoDescripcion;
            set => PonSiCambia(ref _pagoDescripcion, value ?? string.Empty);
        }

        public string ErrorPago => _errorPago;
        public bool TieneErrorPago => _tieneErrorPago;
        public bool ErrorMontoPago => _errorMontoPago;
        public bool ErrorFechaPago => _errorFechaPago;

        // ===== Carga de datos =====

        public async Task RefrescarAsync()
        {
            _cargando = true;
            Avisar(nameof(Cargando));
            Avisar(nameof(SinEmpleados));

            int? idPrevio = _empleadoSeleccionado?.Id;

            try
            {
                var configuracion = await _configuracionService.ObtenerAsync();
                _simboloMoneda = string.IsNullOrWhiteSpace(configuracion.Moneda)
                    ? "$"
                    : configuracion.Moneda.Trim();
                Avisar(nameof(SimboloMoneda));

                var todos = await _empleadoService.ObtenerTodosAsync(soloActivos: false);
                _todos.Clear();
                _todos.AddRange(todos);

                ReconstruirListaEmpleados(idPrevio);
                ActualizarResumen();
                _inicializado = true;
                await CargarDetalleSeleccionadoAsync();
            }
            catch (Exception)
            {
                _resumenEmpleados = "Error al cargar";
                Avisar(nameof(ResumenEmpleados));
                Dialogo.Error(
                    "No se pudo cargar Empleados",
                    "Revisa la base de datos y vuelve a intentarlo.",
                    string.Empty);
            }
            finally
            {
                _cargando = false;
                Avisar(nameof(Cargando));
                Avisar(nameof(SinEmpleados));
                Avisar(nameof(HayEmpleados));
                Avisar(nameof(SinEmpleadoSeleccionadoVisible));
                Avisar(nameof(HayInactivosOcultos));
                Avisar(nameof(ResumenEstado));
            }
        }

        private void ReconstruirListaEmpleados(int? preferidoId)
        {
            int? idActual = preferidoId ?? _empleadoSeleccionado?.Id;

            var visibles = _todos
                .Where(e => _incluirInactivos || e.Activo)
                .OrderByDescending(e => e.Activo)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            _diferirDetalle = true;
            Empleados.Clear();
            foreach (var empleado in visibles)
                Empleados.Add(new EmpleadoItemViewModel(empleado));

            var seleccion = idActual.HasValue
                ? Empleados.FirstOrDefault(e => e.Id == idActual.Value)
                : null;
            seleccion ??= Empleados.FirstOrDefault();
            EmpleadoSeleccionado = seleccion;
            _diferirDetalle = false;

            Avisar(nameof(HayEmpleados));
            Avisar(nameof(SinEmpleados));
            Avisar(nameof(SinEmpleadoSeleccionadoVisible));
            Avisar(nameof(HayInactivosOcultos));
            Avisar(nameof(TituloVacioEmpleados));
            Avisar(nameof(MensajeVacioEmpleados));
        }

        private void ActualizarResumen()
        {
            int activos = _todos.Count(e => e.Activo);
            int inactivos = _todos.Count(e => !e.Activo);

            if (_todos.Count == 0)
            {
                _resumenEmpleados = "Sin empleados registrados";
            }
            else
            {
                string parteActivos = activos == 1 ? "1 empleado activo" : $"{activos} empleados activos";
                string parteInactivos = inactivos == 1 ? "1 inactivo" : $"{inactivos} inactivos";
                _resumenEmpleados = inactivos > 0 ? $"{parteActivos} · {parteInactivos}" : parteActivos;
            }

            Avisar(nameof(ResumenEmpleados));
            Avisar(nameof(ResumenEstado));
            Avisar(nameof(HayInactivosOcultos));
        }

        private async Task RecargarListaYDetalleAsync(int? preferidoId)
        {
            try
            {
                var todos = await _empleadoService.ObtenerTodosAsync(soloActivos: false);
                _todos.Clear();
                _todos.AddRange(todos);
                ReconstruirListaEmpleados(preferidoId);
                ActualizarResumen();
                await CargarDetalleSeleccionadoAsync();
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo actualizar la lista de empleados",
                    "Revisa la base de datos e inténtalo de nuevo.",
                    string.Empty);
            }
        }

        private async Task CargarDetalleSeleccionadoAsync()
        {
            int version = ++_versionDetalle;
            var empleado = _empleadoSeleccionado;
            _asistenciaHoy = null;
            _cargandoDetalle = empleado != null;

            if (empleado == null)
            {
                Asistencias.Clear();
                Pagos.Clear();
                _resumenAsistencia = string.Empty;
                _resumenPagos = string.Empty;
                AvisarDetalle();
                return;
            }

            AvisarDetalle();

            try
            {
                var asistencias = await _asistenciaService.ObtenerAsistenciasAsync(empleado.Id);
                var pagos = await _pagoEmpleadoService.ObtenerPagosAsync(empleado.Id);
                if (version != _versionDetalle)
                    return;

                var hoy = DateOnly.FromDateTime(DateTime.Now);
                _asistenciaHoy = asistencias.FirstOrDefault(a => a.Fecha == hoy);

                Asistencias.Clear();
                foreach (var asistencia in asistencias.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id))
                    Asistencias.Add(new AsistenciaItemViewModel(asistencia));

                Pagos.Clear();
                foreach (var pago in pagos)
                    Pagos.Add(new PagoEmpleadoItemViewModel(pago, _simboloMoneda));

                _resumenAsistencia = Asistencias.Count == 1 ? "1 registro" : $"{Asistencias.Count} registros";
                decimal totalPagos = pagos.Sum(p => p.Monto);
                _resumenPagos = (pagos.Count == 1 ? "1 pago" : $"{pagos.Count} pagos")
                    + $" · {Formato.Moneda(totalPagos, _simboloMoneda)} en total";
            }
            catch (Exception)
            {
                if (version == _versionDetalle)
                {
                    Dialogo.Error(
                        "No se pudo cargar el detalle del empleado",
                        "Revisa la base de datos e inténtalo de nuevo.",
                        string.Empty);
                }
            }
            finally
            {
                if (version == _versionDetalle)
                {
                    _cargandoDetalle = false;
                    AvisarDetalle();
                }
            }
        }

        private void AvisarDetalle()
        {
            Avisar(nameof(CargandoDetalle));
            Avisar(nameof(MostrarBotonEntrada));
            Avisar(nameof(MostrarBotonSalida));
            Avisar(nameof(AsistenciaHoyCompleta));
            Avisar(nameof(EstadoHoyTexto));
            Avisar(nameof(EstadoHoyDetalle));
            Avisar(nameof(HayAsistencias));
            Avisar(nameof(SinAsistencias));
            Avisar(nameof(ResumenAsistencia));
            Avisar(nameof(HayPagos));
            Avisar(nameof(SinPagos));
            Avisar(nameof(ResumenPagos));
            Avisar(nameof(PagoSubtitulo));
        }

        private void SeleccionarSeccion(PestanaViewModel pestana)
        {
            if (_seccionEmpleado == pestana.Clave)
                return;

            _seccionEmpleado = pestana.Clave;
            foreach (var item in Secciones)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            Avisar(nameof(EsSeccionAsistencia));
            Avisar(nameof(EsSeccionPagos));
        }

        // ===== Asistencia =====

        private async Task RegistrarEntradaAsync()
        {
            var empleado = _empleadoSeleccionado;
            if (empleado == null)
                return;

            AsistenciaEmpleado asistencia;
            try
            {
                asistencia = await _asistenciaService.RegistrarAsistenciaAsync(empleado.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo registrar la entrada", ex.Message, string.Empty);
                await CargarDetalleSeleccionadoAsync();
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo registrar la entrada",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await CargarDetalleSeleccionadoAsync();
            string hora = asistencia.HoraEntrada?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "ahora";
            Dialogo.Exito(
                "Entrada registrada",
                $"{empleado.Nombre} marcó entrada a las {hora}.",
                "Recuerda marcar la salida al terminar la jornada.");
        }

        private async Task RegistrarSalidaAsync()
        {
            var empleado = _empleadoSeleccionado;
            var asistenciaHoy = _asistenciaHoy;
            if (empleado == null || asistenciaHoy == null)
                return;

            AsistenciaEmpleado asistencia;
            try
            {
                asistencia = await _asistenciaService.RegistrarSalidaAsync(asistenciaHoy.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo registrar la salida", ex.Message, string.Empty);
                await CargarDetalleSeleccionadoAsync();
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo registrar la salida",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await CargarDetalleSeleccionadoAsync();
            string hora = asistencia.HoraSalida?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "ahora";
            Dialogo.Exito(
                "Salida registrada",
                $"{empleado.Nombre} marcó salida a las {hora}.",
                "La jornada quedó guardada en el historial de asistencia.");
        }

        // ===== Formulario de empleado =====

        private void AbrirFormularioNuevo()
        {
            _idEnEdicion = null;
            NombreEmpleado = string.Empty;
            PuestoEmpleado = string.Empty;
            TelefonoEmpleado = string.Empty;
            LimpiarErrorFormulario();

            _formularioTitulo = "Nuevo empleado";
            _formularioSubtitulo = "Solo el nombre es obligatorio; lo demás ayuda a tener sus datos a mano.";
            Avisar(nameof(FormularioTitulo));
            Avisar(nameof(FormularioSubtitulo));

            _formularioVisible = true;
            Avisar(nameof(FormularioVisible));
        }

        private void AbrirFormularioEdicion(EmpleadoItemViewModel item)
        {
            var empleado = _todos.FirstOrDefault(e => e.Id == item.Id);
            if (empleado == null)
                return;

            _idEnEdicion = empleado.Id;
            NombreEmpleado = empleado.Nombre;
            PuestoEmpleado = empleado.Puesto ?? string.Empty;
            TelefonoEmpleado = empleado.Telefono ?? string.Empty;
            LimpiarErrorFormulario();

            _formularioTitulo = "Editar empleado";
            _formularioSubtitulo = "Cambia sus datos. Para activarlo o desactivarlo usa los botones de su ficha.";
            Avisar(nameof(FormularioTitulo));
            Avisar(nameof(FormularioSubtitulo));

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

        private async Task GuardarEmpleadoAsync()
        {
            LimpiarErrorFormulario();
            string nombre = _nombreEmpleado.Trim();
            if (nombre.Length == 0)
            {
                MostrarErrorFormulario("El nombre del empleado es obligatorio.", nameof(ErrorNombreEmpleado));
                return;
            }

            bool eraEdicion = _idEnEdicion.HasValue;
            var empleado = new Empleado
            {
                Id = _idEnEdicion ?? 0,
                Nombre = nombre,
                Puesto = _puestoEmpleado,
                Telefono = _telefonoEmpleado
            };

            int idGuardado;
            try
            {
                if (eraEdicion)
                {
                    await _empleadoService.ModificarAsync(empleado);
                    idGuardado = empleado.Id;
                }
                else
                {
                    var creado = await _empleadoService.AgregarAsync(empleado);
                    idGuardado = creado.Id;
                }
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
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
            await RecargarListaYDetalleAsync(idGuardado);

            Dialogo.Exito(
                eraEdicion ? "Empleado actualizado" : "Empleado agregado",
                eraEdicion
                    ? $"Los datos de {nombre} quedaron actualizados."
                    : $"{nombre} ya aparece en la lista de empleados.",
                eraEdicion
                    ? string.Empty
                    : "Selecciónalo en la lista para registrar su asistencia y pagos.");
        }

        private void PedirDesactivarEmpleado(EmpleadoItemViewModel item)
        {
            Dialogo.Confirmar(
                $"¿Desactivar a {item.Nombre}?",
                $"«{item.Nombre}» dejará de aparecer entre los empleados activos.",
                "Sus asistencias y pagos se conservan. Podrás reactivarlo cuando quieras.",
                "Sí, desactivar",
                () => DesactivarEmpleadoAsync(item));
        }

        private async Task DesactivarEmpleadoAsync(EmpleadoItemViewModel item)
        {
            try
            {
                await _empleadoService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo desactivar al empleado", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo desactivar al empleado",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await RecargarListaYDetalleAsync(item.Id);
            Dialogo.Exito(
                "Empleado desactivado",
                $"{item.Nombre} ya no aparece entre los activos.",
                "Su historial se conserva. Puedes verlo y reactivarlo con «Mostrar inactivos».");
        }

        private async Task ReactivarEmpleadoAsync(EmpleadoItemViewModel item)
        {
            try
            {
                await _empleadoService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo reactivar al empleado", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo reactivar al empleado",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await RecargarListaYDetalleAsync(item.Id);
            Dialogo.Exito("Empleado reactivado", $"{item.Nombre} vuelve a estar activo.", string.Empty);
        }

        // ===== Pagos =====

        private void AbrirPago()
        {
            var empleado = _empleadoSeleccionado;
            if (empleado == null)
                return;

            _pagoMontoTexto = string.Empty;
            _pagoFechaTexto = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            _pagoDescripcion = string.Empty;
            _pagoSubtitulo = $"Para {empleado.Nombre}";
            LimpiarErrorPago();

            Avisar(nameof(PagoMontoTexto));
            Avisar(nameof(PagoFechaTexto));
            Avisar(nameof(PagoDescripcion));
            Avisar(nameof(PagoSubtitulo));

            _pagoVisible = true;
            Avisar(nameof(PagoVisible));
        }

        private void CerrarPago()
        {
            if (!_pagoVisible)
                return;

            _pagoVisible = false;
            Avisar(nameof(PagoVisible));
        }

        private async Task GuardarPagoAsync()
        {
            var empleado = _empleadoSeleccionado;
            if (empleado == null)
                return;

            LimpiarErrorPago();

            decimal? monto = Formato.ParsearMonto(_pagoMontoTexto);
            if (monto is null)
            {
                MostrarErrorPago("Escribe un monto válido (por ejemplo 350 o 1250.50).", nameof(ErrorMontoPago));
                return;
            }
            if (monto.Value <= 0)
            {
                MostrarErrorPago("El monto del pago debe ser mayor a cero.", nameof(ErrorMontoPago));
                return;
            }
            if (!Formato.TryParsearFecha(_pagoFechaTexto, out DateOnly fecha))
            {
                MostrarErrorPago("Escribe una fecha válida (dd/mm/aaaa).", nameof(ErrorFechaPago));
                return;
            }

            try
            {
                await _pagoEmpleadoService.RegistrarPagoAsync(empleado.Id, monto.Value, fecha, _pagoDescripcion);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorPago(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorPago("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            CerrarPago();
            await CargarDetalleSeleccionadoAsync();

            Dialogo.Exito(
                "Pago registrado",
                $"Se registró un pago de {Formato.Moneda(monto.Value, _simboloMoneda)} a {empleado.Nombre}.",
                "También se guardó como gasto en Finanzas (categoría «Salarios»).");
        }

        // ===== Mensajes =====

        private void MostrarErrorFormulario(string mensaje, string? campo = null)
        {
            _errorNombreEmpleado = campo == nameof(ErrorNombreEmpleado);
            _errorFormulario = mensaje;
            _tieneErrorFormulario = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorFormulario));
            Avisar(nameof(TieneErrorFormulario));
            Avisar(nameof(ErrorNombreEmpleado));
        }

        private void LimpiarErrorFormulario() => MostrarErrorFormulario(string.Empty);

        private void MostrarErrorPago(string mensaje, string? campo = null)
        {
            _errorMontoPago = campo == nameof(ErrorMontoPago);
            _errorFechaPago = campo == nameof(ErrorFechaPago);
            _errorPago = mensaje;
            _tieneErrorPago = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorPago));
            Avisar(nameof(TieneErrorPago));
            Avisar(nameof(ErrorMontoPago));
            Avisar(nameof(ErrorFechaPago));
        }

        private void LimpiarErrorPago() => MostrarErrorPago(string.Empty);
    }
}
