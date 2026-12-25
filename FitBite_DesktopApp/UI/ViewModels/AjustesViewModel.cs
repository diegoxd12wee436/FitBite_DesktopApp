using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un metodo de pago en la lista de Ajustes (renombrar, predeterminado, activar).
    public sealed class MetodoPagoGestionViewModel : ObservableObject
    {
        private bool _enEdicion;
        private string _nombreEditable;
        private bool _errorNombre;

        public MetodoPagoGestionViewModel(int id, string nombre, bool activo, bool esPredeterminado)
        {
            Id = id;
            Nombre = nombre;
            Activo = activo;
            EsPredeterminado = esPredeterminado;
            _nombreEditable = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }
        public bool Activo { get; }
        public bool EsPredeterminado { get; }

        public bool EsActivo => Activo;
        public bool EsInactivo => !Activo;
        public bool MostrarPredeterminado => Activo && !EsPredeterminado;
        public bool MostrarDesactivar => Activo && !EsPredeterminado;
        public bool MostrarReactivar => !Activo;

        public bool EnEdicion
        {
            get => _enEdicion;
            private set => PonSiCambia(ref _enEdicion, value);
        }

        public string NombreEditable
        {
            get => _nombreEditable;
            set => PonSiCambia(ref _nombreEditable, value ?? string.Empty);
        }

        public bool ErrorNombre
        {
            get => _errorNombre;
            set => PonSiCambia(ref _errorNombre, value);
        }

        public string NombreRenombrarAccesible => $"Renombrar método {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar método {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar método {Nombre}";
        public string NombrePredeterminadoAccesible => $"Hacer predeterminado el método {Nombre}";
        public string NombreGuardarAccesible => $"Guardar nombre de {Nombre}";
        public string NombreCancelarEdicionAccesible => $"Cancelar cambio de nombre de {Nombre}";

        public void IniciarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = true;
        }

        public void CancelarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = false;
        }
    }

    // Una localizacion (region) en la lista de Ajustes: renombrar, hacer principal, activar.
    public sealed class LocalizacionGestionViewModel : ObservableObject
    {
        private bool _enEdicion;
        private string _nombreEditable;
        private bool _errorNombre;

        public LocalizacionGestionViewModel(int id, string nombre, bool activa, bool esBase)
        {
            Id = id;
            Nombre = nombre;
            Activa = activa;
            EsBase = esBase;
            _nombreEditable = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }
        public bool Activa { get; }
        public bool EsBase { get; }

        public bool EsActiva => Activa;
        public bool EsInactiva => !Activa;
        public bool EsPrincipal => EsBase;
        public bool MostrarEstablecerBase => Activa && !EsBase;
        public bool MostrarDesactivar => Activa && !EsBase;
        public bool MostrarReactivar => !Activa;

        public bool EnEdicion
        {
            get => _enEdicion;
            private set => PonSiCambia(ref _enEdicion, value);
        }

        public string NombreEditable
        {
            get => _nombreEditable;
            set => PonSiCambia(ref _nombreEditable, value ?? string.Empty);
        }

        public bool ErrorNombre
        {
            get => _errorNombre;
            set => PonSiCambia(ref _errorNombre, value);
        }

        public string NombreRenombrarAccesible => $"Renombrar localización {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar localización {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar localización {Nombre}";
        public string NombrePrincipalAccesible => $"Hacer principal la localización {Nombre}";
        public string NombreGuardarAccesible => $"Guardar nombre de {Nombre}";
        public string NombreCancelarEdicionAccesible => $"Cancelar cambio de nombre de {Nombre}";

        public void IniciarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = true;
        }

        public void CancelarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = false;
        }
    }

    // Pantalla Ajustes: datos del negocio, metodos de pago, localizaciones, respaldos y Telegram.
    public sealed class AjustesViewModel : ObservableObject
    {
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly MetodoPagoService _metodoPagoService;
        private readonly LocalizacionService _localizacionService;
        private readonly RespaldoService _respaldoService;
        private readonly IAlmacenRespaldos _almacenRespaldos;
        private readonly IConfiguracionTelegramStore _telegramStore;

        private ConfiguracionNegocio? _configuracion;
        private bool _inicializado;
        private bool _cargando = true;
        private string _seccionActiva = "negocio";

        // Datos del negocio
        private string _nombreNegocio = string.Empty;
        private string _moneda = "$";
        private string _errorNegocio = string.Empty;
        private bool _tieneErrorNegocio;
        private bool _errorNombreNegocio;
        private bool _errorMoneda;

        // Metodos de pago
        private string _nuevoMetodoNombre = string.Empty;
        private string _errorMetodos = string.Empty;
        private bool _tieneErrorMetodos;
        private bool _errorNuevoMetodo;
        private string _avisoMetodos = string.Empty;
        private bool _tieneAvisoMetodos;

        // Localizaciones
        private string _nuevaLocalizacionNombre = string.Empty;
        private string _errorLocalizaciones = string.Empty;
        private bool _tieneErrorLocalizaciones;
        private bool _errorNuevaLocalizacion;
        private string _avisoLocalizaciones = string.Empty;
        private bool _tieneAvisoLocalizaciones;

        // Respaldos
        private string _carpetaRespaldos = string.Empty;
        private string _ultimoRespaldoTexto = "Aún no hay respaldos";
        private string _resumenRespaldos = "Sin respaldos guardados";

        // Telegram
        private bool _telegramActivo = true;
        private string _telegramToken = string.Empty;
        private string _telegramChatsTexto = string.Empty;
        private string _errorTelegram = string.Empty;
        private bool _tieneErrorTelegram;
        private bool _errorTokenTelegram;
        private bool _errorChatsTelegram;

        public AjustesViewModel(
            ConfiguracionNegocioService configuracionService,
            MetodoPagoService metodoPagoService,
            LocalizacionService localizacionService,
            RespaldoService respaldoService,
            IAlmacenRespaldos almacenRespaldos,
            IConfiguracionTelegramStore telegramStore)
        {
            _configuracionService = configuracionService;
            _metodoPagoService = metodoPagoService;
            _localizacionService = localizacionService;
            _respaldoService = respaldoService;
            _almacenRespaldos = almacenRespaldos;
            _telegramStore = telegramStore;

            Secciones.Add(new PestanaViewModel("negocio", "Negocio"));
            Secciones.Add(new PestanaViewModel("pagos", "Métodos de pago"));
            Secciones.Add(new PestanaViewModel("localizaciones", "Localizaciones"));
            Secciones.Add(new PestanaViewModel("respaldos", "Respaldos"));
            Secciones.Add(new PestanaViewModel("telegram", "Telegram"));
            Secciones[0].FijarSeleccionada(true);

            SeleccionarSeccionCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarSeccion(pestana);
            });
            GuardarNegocioCommand = new AsyncRelayCommand(_ => GuardarNegocioAsync());
            AgregarMetodoCommand = new AsyncRelayCommand(_ => AgregarMetodoAsync());
            IniciarRenombrarMetodoCommand = new RelayCommand(p =>
            {
                if (p is MetodoPagoGestionViewModel item)
                    IniciarRenombrarMetodo(item);
            });
            GuardarNombreMetodoCommand = new AsyncRelayCommand(p =>
                p is MetodoPagoGestionViewModel item ? GuardarNombreMetodoAsync(item) : Task.CompletedTask);
            CancelarRenombrarMetodoCommand = new RelayCommand(p =>
            {
                if (p is MetodoPagoGestionViewModel item)
                {
                    item.CancelarEdicion();
                    LimpiarErrorMetodos();
                }
            });
            PedirDesactivarMetodoCommand = new RelayCommand(p =>
            {
                if (p is MetodoPagoGestionViewModel item && item.Activo)
                    PedirDesactivarMetodo(item);
            });
            ReactivarMetodoCommand = new AsyncRelayCommand(p =>
                p is MetodoPagoGestionViewModel item ? ReactivarMetodoAsync(item) : Task.CompletedTask);
            EstablecerPredeterminadoCommand = new AsyncRelayCommand(p =>
                p is MetodoPagoGestionViewModel item ? EstablecerPredeterminadoAsync(item) : Task.CompletedTask);

            AgregarLocalizacionCommand = new AsyncRelayCommand(_ => AgregarLocalizacionAsync());
            IniciarRenombrarLocalizacionCommand = new RelayCommand(p =>
            {
                if (p is LocalizacionGestionViewModel item)
                    IniciarRenombrarLocalizacion(item);
            });
            GuardarNombreLocalizacionCommand = new AsyncRelayCommand(p =>
                p is LocalizacionGestionViewModel item ? GuardarNombreLocalizacionAsync(item) : Task.CompletedTask);
            CancelarRenombrarLocalizacionCommand = new RelayCommand(p =>
            {
                if (p is LocalizacionGestionViewModel item)
                {
                    item.CancelarEdicion();
                    LimpiarErrorLocalizaciones();
                }
            });
            PedirDesactivarLocalizacionCommand = new RelayCommand(p =>
            {
                if (p is LocalizacionGestionViewModel item && item.Activa && !item.EsBase)
                    PedirDesactivarLocalizacion(item);
            });
            ReactivarLocalizacionCommand = new AsyncRelayCommand(p =>
                p is LocalizacionGestionViewModel item ? ReactivarLocalizacionAsync(item) : Task.CompletedTask);
            PedirEstablecerBaseCommand = new RelayCommand(p =>
            {
                if (p is LocalizacionGestionViewModel item && item.Activa && !item.EsBase)
                    PedirEstablecerBase(item);
            });

            CrearRespaldoCommand = new AsyncRelayCommand(_ => CrearRespaldoAsync());
            AbrirCarpetaRespaldosCommand = new RelayCommand(_ => AbrirCarpetaRespaldos());
            GuardarTelegramCommand = new AsyncRelayCommand(_ => GuardarTelegramAsync());
        }

        public ObservableCollection<PestanaViewModel> Secciones { get; } = new();
        public ObservableCollection<MetodoPagoGestionViewModel> MetodosPago { get; } = new();
        public ObservableCollection<LocalizacionGestionViewModel> Localizaciones { get; } = new();

        public RelayCommand SeleccionarSeccionCommand { get; }
        public AsyncRelayCommand GuardarNegocioCommand { get; }
        public AsyncRelayCommand AgregarMetodoCommand { get; }
        public RelayCommand IniciarRenombrarMetodoCommand { get; }
        public AsyncRelayCommand GuardarNombreMetodoCommand { get; }
        public RelayCommand CancelarRenombrarMetodoCommand { get; }
        public RelayCommand PedirDesactivarMetodoCommand { get; }
        public AsyncRelayCommand ReactivarMetodoCommand { get; }
        public AsyncRelayCommand EstablecerPredeterminadoCommand { get; }
        public AsyncRelayCommand AgregarLocalizacionCommand { get; }
        public RelayCommand IniciarRenombrarLocalizacionCommand { get; }
        public AsyncRelayCommand GuardarNombreLocalizacionCommand { get; }
        public RelayCommand CancelarRenombrarLocalizacionCommand { get; }
        public RelayCommand PedirDesactivarLocalizacionCommand { get; }
        public AsyncRelayCommand ReactivarLocalizacionCommand { get; }
        public RelayCommand PedirEstablecerBaseCommand { get; }
        public AsyncRelayCommand CrearRespaldoCommand { get; }
        public RelayCommand AbrirCarpetaRespaldosCommand { get; }
        public AsyncRelayCommand GuardarTelegramCommand { get; }

        public DialogoViewModel Dialogo { get; } = new();

        // Avisa al Shell para que refresque el nombre y la moneda en toda la app.
        public event EventHandler? ConfiguracionGuardada;

        // ===== Secciones =====

        public bool Cargando => _cargando;
        public bool EsSeccionNegocio => _seccionActiva == "negocio";
        public bool EsSeccionPagos => _seccionActiva == "pagos";
        public bool EsSeccionLocalizaciones => _seccionActiva == "localizaciones";
        public bool EsSeccionRespaldos => _seccionActiva == "respaldos";
        public bool EsSeccionTelegram => _seccionActiva == "telegram";

        public string ResumenEstado
        {
            get
            {
                if (!_inicializado || _configuracion == null)
                    return "Cargando...";
                return $"{_configuracion.NombreNegocio} · Moneda {_configuracion.Moneda}";
            }
        }

        // ===== Datos del negocio =====

        public string NombreNegocio
        {
            get => _nombreNegocio;
            set
            {
                if (!PonSiCambia(ref _nombreNegocio, value ?? string.Empty))
                    return;
                Avisar(nameof(VistaPreviaNombreNegocio));
            }
        }

        public string VistaPreviaNombreNegocio =>
            string.IsNullOrWhiteSpace(_nombreNegocio) ? "Nombre de tu negocio" : _nombreNegocio.Trim();

        public string Moneda
        {
            get => _moneda;
            set
            {
                if (!PonSiCambia(ref _moneda, value ?? string.Empty))
                    return;
                Avisar(nameof(VistaPreviaMonedaTexto));
            }
        }

        public string VistaPreviaMonedaTexto
        {
            get
            {
                string simbolo = string.IsNullOrWhiteSpace(_moneda) ? "$" : _moneda.Trim();
                return Formato.Moneda(120, simbolo);
            }
        }

        public string ErrorNegocio => _errorNegocio;
        public bool TieneErrorNegocio => _tieneErrorNegocio;
        public bool ErrorNombreNegocio => _errorNombreNegocio;
        public bool ErrorMoneda => _errorMoneda;

        // ===== Metodos de pago =====

        public string NuevoMetodoNombre
        {
            get => _nuevoMetodoNombre;
            set
            {
                if (!PonSiCambia(ref _nuevoMetodoNombre, value ?? string.Empty))
                    return;
                Avisar(nameof(MostrarPlaceholderNuevoMetodo));
            }
        }

        public bool MostrarPlaceholderNuevoMetodo => _nuevoMetodoNombre.Length == 0;
        public bool SinMetodosPago => MetodosPago.Count == 0;
        public string ErrorMetodos => _errorMetodos;
        public bool TieneErrorMetodos => _tieneErrorMetodos;
        public bool ErrorNuevoMetodo => _errorNuevoMetodo;
        public string AvisoMetodos => _avisoMetodos;
        public bool TieneAvisoMetodos => _tieneAvisoMetodos;

        // ===== Localizaciones =====

        public string NuevaLocalizacionNombre
        {
            get => _nuevaLocalizacionNombre;
            set
            {
                if (!PonSiCambia(ref _nuevaLocalizacionNombre, value ?? string.Empty))
                    return;
                Avisar(nameof(MostrarPlaceholderNuevaLocalizacion));
            }
        }

        public bool MostrarPlaceholderNuevaLocalizacion => _nuevaLocalizacionNombre.Length == 0;
        public bool SinLocalizaciones => Localizaciones.Count == 0;
        public bool HayLocalizaciones => Localizaciones.Count > 0;
        public string ErrorLocalizaciones => _errorLocalizaciones;
        public bool TieneErrorLocalizaciones => _tieneErrorLocalizaciones;
        public bool ErrorNuevaLocalizacion => _errorNuevaLocalizacion;
        public string AvisoLocalizaciones => _avisoLocalizaciones;
        public bool TieneAvisoLocalizaciones => _tieneAvisoLocalizaciones;

        // ===== Respaldos =====

        public string CarpetaRespaldos => _carpetaRespaldos;
        public string UltimoRespaldoTexto => _ultimoRespaldoTexto;
        public string ResumenRespaldos => _resumenRespaldos;

        // ===== Telegram =====

        public bool TelegramActivo
        {
            get => _telegramActivo;
            set => PonSiCambia(ref _telegramActivo, value);
        }

        public string TelegramToken
        {
            get => _telegramToken;
            set => PonSiCambia(ref _telegramToken, value ?? string.Empty);
        }

        public string TelegramChatsTexto
        {
            get => _telegramChatsTexto;
            set => PonSiCambia(ref _telegramChatsTexto, value ?? string.Empty);
        }

        public string ErrorTelegram => _errorTelegram;
        public bool TieneErrorTelegram => _tieneErrorTelegram;
        public bool ErrorTokenTelegram => _errorTokenTelegram;
        public bool ErrorChatsTelegram => _errorChatsTelegram;

        // ===== Carga de datos =====

        public async Task RefrescarAsync()
        {
            _cargando = true;
            Avisar(nameof(Cargando));

            try
            {
                await CargarConfiguracionAsync(actualizarCampos: true);
                await CargarMetodosPagoAsync();
                await CargarLocalizacionesAsync();
                await CargarRespaldosAsync();
                await CargarTelegramAsync();
                _inicializado = true;
                Avisar(nameof(ResumenEstado));
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo cargar Ajustes",
                    "Revisa la base de datos y vuelve a intentarlo.",
                    string.Empty);
            }
            finally
            {
                _cargando = false;
                Avisar(nameof(Cargando));
            }
        }

        private async Task CargarConfiguracionAsync(bool actualizarCampos)
        {
            var configuracion = await _configuracionService.ObtenerAsync();
            _configuracion = new ConfiguracionNegocio
            {
                Id = configuracion.Id,
                NombreNegocio = configuracion.NombreNegocio,
                Moneda = configuracion.Moneda,
                Logo = configuracion.Logo,
                RutaRespaldo = configuracion.RutaRespaldo
            };

            if (actualizarCampos)
            {
                LimpiarErrorNegocio();
                NombreNegocio = _configuracion.NombreNegocio;
                Moneda = _configuracion.Moneda;
            }

            Avisar(nameof(ResumenEstado));
        }

        private async Task CargarMetodosPagoAsync()
        {
            var metodos = await _metodoPagoService.ObtenerTodosAsync(soloActivos: false);
            MetodosPago.Clear();
            foreach (var metodo in metodos
                .OrderByDescending(m => m.EsPredeterminado)
                .ThenByDescending(m => m.Activo)
                .ThenBy(m => m.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                MetodosPago.Add(new MetodoPagoGestionViewModel(
                    metodo.Id, metodo.Nombre, metodo.Activo, metodo.EsPredeterminado));
            }

            Avisar(nameof(SinMetodosPago));
        }

        private async Task CargarLocalizacionesAsync()
        {
            var localizaciones = await _localizacionService.ObtenerTodasAsync(soloActivas: false);
            Localizaciones.Clear();
            foreach (var localizacion in localizaciones
                .OrderByDescending(l => l.EsBase)
                .ThenByDescending(l => l.Activa)
                .ThenBy(l => l.Nombre, StringComparer.CurrentCultureIgnoreCase))
            {
                Localizaciones.Add(new LocalizacionGestionViewModel(
                    localizacion.Id, localizacion.Nombre, localizacion.Activa, localizacion.EsBase));
            }

            Avisar(nameof(SinLocalizaciones));
            Avisar(nameof(HayLocalizaciones));
        }

        private async Task CargarRespaldosAsync()
        {
            string carpeta = string.IsNullOrWhiteSpace(_configuracion?.RutaRespaldo)
                ? _almacenRespaldos.CarpetaRespaldosPorDefecto
                : _configuracion!.RutaRespaldo!.Trim();
            _carpetaRespaldos = carpeta;
            Avisar(nameof(CarpetaRespaldos));

            int cantidad = 0;
            string ultimoTexto = "Aún no hay respaldos";

            try
            {
                var lista = await _almacenRespaldos.ListarRespaldosAsync(carpeta);
                cantidad = lista.Count;

                string? ultimo = lista.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(ultimo))
                {
                    try
                    {
                        if (File.Exists(ultimo))
                            ultimoTexto = Formato.FechaHora(File.GetLastWriteTime(ultimo));
                        else
                            ultimoTexto = Path.GetFileName(ultimo);
                    }
                    catch
                    {
                        ultimoTexto = Path.GetFileName(ultimo);
                    }
                }
            }
            catch
            {
                _resumenRespaldos = "No se pudieron revisar los respaldos";
                _ultimoRespaldoTexto = "Revisa la carpeta de respaldos";
                Avisar(nameof(ResumenRespaldos));
                Avisar(nameof(UltimoRespaldoTexto));
                return;
            }

            _resumenRespaldos = cantidad == 0
                ? "Sin respaldos guardados"
                : cantidad == 1
                    ? "1 respaldo guardado"
                    : $"{cantidad} respaldos guardados";
            _ultimoRespaldoTexto = ultimoTexto;

            Avisar(nameof(ResumenRespaldos));
            Avisar(nameof(UltimoRespaldoTexto));
        }

        private async Task CargarTelegramAsync()
        {
            ConfiguracionTelegram? configuracion = null;
            try
            {
                configuracion = await _telegramStore.ObtenerAsync();
            }
            catch
            {
                // Si el archivo no se puede leer se muestran valores vacios.
            }

            _telegramActivo = configuracion?.Activo ?? true;
            _telegramToken = configuracion?.Token ?? string.Empty;
            _telegramChatsTexto = configuracion != null
                ? string.Join(Environment.NewLine, configuracion.ChatsPermitidos)
                : string.Empty;
            LimpiarErrorTelegram();

            Avisar(nameof(TelegramActivo));
            Avisar(nameof(TelegramToken));
            Avisar(nameof(TelegramChatsTexto));
        }

        private void SeleccionarSeccion(PestanaViewModel pestana)
        {
            if (_seccionActiva == pestana.Clave)
                return;

            _seccionActiva = pestana.Clave;
            foreach (var item in Secciones)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            Avisar(nameof(EsSeccionNegocio));
            Avisar(nameof(EsSeccionPagos));
            Avisar(nameof(EsSeccionLocalizaciones));
            Avisar(nameof(EsSeccionRespaldos));
            Avisar(nameof(EsSeccionTelegram));
        }

        // ===== Datos del negocio =====

        private async Task GuardarNegocioAsync()
        {
            LimpiarErrorNegocio();
            string nombre = _nombreNegocio.Trim();
            string moneda = _moneda.Trim();

            if (nombre.Length == 0)
            {
                MostrarErrorNegocio("El nombre del negocio es obligatorio.", nameof(ErrorNombreNegocio));
                return;
            }
            if (moneda.Length == 0)
            {
                MostrarErrorNegocio("La moneda es obligatoria (por ejemplo C$, $ o Q).", nameof(ErrorMoneda));
                return;
            }

            var configuracion = new ConfiguracionNegocio
            {
                Id = 1,
                NombreNegocio = nombre,
                Moneda = moneda,
                Logo = _configuracion?.Logo,
                RutaRespaldo = _configuracion?.RutaRespaldo
            };

            try
            {
                await _configuracionService.GuardarAsync(configuracion);
            }
            catch (ReglaNegocioException ex)
            {
                MostrarErrorNegocio(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorNegocio("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorNegocio();
            try
            {
                await CargarConfiguracionAsync(actualizarCampos: true);
            }
            catch
            {
                _configuracion = configuracion;
                Avisar(nameof(ResumenEstado));
            }

            ConfiguracionGuardada?.Invoke(this, EventArgs.Empty);
            Dialogo.Exito(
                "Datos del negocio guardados",
                "El nombre y la moneda ya se usan en toda la aplicación.",
                $"Negocio: {nombre}. Moneda: {moneda}.");
        }

        // ===== Metodos de pago =====

        private async Task AgregarMetodoAsync()
        {
            LimpiarErrorMetodos();
            LimpiarAvisoMetodos();

            string nombre = _nuevoMetodoNombre.Trim();
            if (nombre.Length == 0)
            {
                MostrarErrorMetodos("Escribe el nombre del método de pago.", nameof(ErrorNuevoMetodo));
                return;
            }

            MetodoPago creado;
            try
            {
                creado = await _metodoPagoService.AgregarAsync(nombre);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorMetodos(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorMetodos("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorMetodos();
            _nuevoMetodoNombre = string.Empty;
            Avisar(nameof(NuevoMetodoNombre));
            Avisar(nameof(MostrarPlaceholderNuevoMetodo));
            await CargarMetodosPagoAsync();

            MostrarAvisoMetodos(
                $"«{nombre}» se agregó a la lista. " +
                (creado.EsPredeterminado
                    ? "Como no había otros activos, quedó como predeterminado."
                    : "Ya está disponible al cobrar en Vender."));
        }

        private void IniciarRenombrarMetodo(MetodoPagoGestionViewModel item)
        {
            foreach (var otro in MetodosPago)
            {
                if (!ReferenceEquals(otro, item) && otro.EnEdicion)
                    otro.CancelarEdicion();
            }

            LimpiarErrorMetodos();
            LimpiarAvisoMetodos();
            item.IniciarEdicion();
        }

        private async Task GuardarNombreMetodoAsync(MetodoPagoGestionViewModel item)
        {
            LimpiarErrorMetodos();
            LimpiarAvisoMetodos();

            string nuevo = item.NombreEditable.Trim();
            if (nuevo.Length == 0)
            {
                MostrarErrorMetodos("El nombre del método de pago es obligatorio.", null, item);
                return;
            }
            if (nuevo == item.Nombre)
            {
                item.CancelarEdicion();
                LimpiarErrorMetodos();
                return;
            }

            string anterior = item.Nombre;
            try
            {
                await _metodoPagoService.RenombrarAsync(item.Id, nuevo);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorMetodos(ex.Message, null, item);
                return;
            }
            catch (Exception)
            {
                MostrarErrorMetodos("Ocurrió un error inesperado. Inténtalo de nuevo.", null, item);
                return;
            }

            LimpiarErrorMetodos();
            await CargarMetodosPagoAsync();
            MostrarAvisoMetodos($"«{anterior}» ahora se llama «{nuevo}».");
        }

        private async Task EstablecerPredeterminadoAsync(MetodoPagoGestionViewModel item)
        {
            LimpiarAvisoMetodos();
            try
            {
                await _metodoPagoService.EstablecerPredeterminadoAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorMetodos(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorMetodos("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorMetodos();
            await CargarMetodosPagoAsync();
            MostrarAvisoMetodos($"«{item.Nombre}» aparecerá seleccionado al cobrar.");
        }

        private void PedirDesactivarMetodo(MetodoPagoGestionViewModel item)
        {
            Dialogo.Confirmar(
                $"¿Desactivar «{item.Nombre}»?",
                "Dejará de aparecer al cobrar en Vender.",
                "Si algún día lo necesitas, puedes reactivarlo desde esta misma lista.",
                "Sí, desactivar",
                () => DesactivarMetodoAsync(item));
        }

        private async Task DesactivarMetodoAsync(MetodoPagoGestionViewModel item)
        {
            LimpiarAvisoMetodos();
            try
            {
                await _metodoPagoService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorMetodos(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorMetodos("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorMetodos();
            await CargarMetodosPagoAsync();
            MostrarAvisoMetodos($"«{item.Nombre}» ya no aparece al cobrar; puedes reactivarlo cuando quieras.");
        }

        private async Task ReactivarMetodoAsync(MetodoPagoGestionViewModel item)
        {
            LimpiarAvisoMetodos();
            try
            {
                await _metodoPagoService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorMetodos(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorMetodos("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorMetodos();
            await CargarMetodosPagoAsync();
            MostrarAvisoMetodos($"«{item.Nombre}» vuelve a estar disponible al cobrar.");
        }

        // ===== Localizaciones =====

        private async Task AgregarLocalizacionAsync()
        {
            LimpiarErrorLocalizaciones();
            LimpiarAvisoLocalizaciones();

            string nombre = _nuevaLocalizacionNombre.Trim();
            if (nombre.Length == 0)
            {
                MostrarErrorLocalizaciones("Escribe el nombre de la nueva localización.", nameof(ErrorNuevaLocalizacion));
                return;
            }

            try
            {
                await _localizacionService.AgregarAsync(nombre);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorLocalizaciones(ex.Message, nameof(ErrorNuevaLocalizacion));
                return;
            }
            catch (Exception)
            {
                MostrarErrorLocalizaciones("No se pudo agregar la localización. Inténtalo de nuevo.");
                return;
            }

            _nuevaLocalizacionNombre = string.Empty;
            Avisar(nameof(NuevaLocalizacionNombre));
            Avisar(nameof(MostrarPlaceholderNuevaLocalizacion));
            await CargarLocalizacionesAsync();
            MostrarAvisoLocalizaciones(
                $"«{nombre}» ya está disponible. Los productos activos se copiaron con el costo y el precio de la localización principal; ajústalos en Productos → Actualizar precios.");
        }

        private void IniciarRenombrarLocalizacion(LocalizacionGestionViewModel item)
        {
            foreach (var otra in Localizaciones)
            {
                if (!ReferenceEquals(otra, item) && otra.EnEdicion)
                    otra.CancelarEdicion();
            }

            LimpiarErrorLocalizaciones();
            LimpiarAvisoLocalizaciones();
            item.IniciarEdicion();
        }

        private async Task GuardarNombreLocalizacionAsync(LocalizacionGestionViewModel item)
        {
            if (!item.EnEdicion)
                return;

            string nuevo = item.NombreEditable.Trim();
            if (nuevo.Length == 0)
            {
                MostrarErrorLocalizaciones("El nombre de la localización es obligatorio.", null, item);
                return;
            }
            if (nuevo == item.Nombre)
            {
                item.CancelarEdicion();
                LimpiarErrorLocalizaciones();
                return;
            }

            string anterior = item.Nombre;
            try
            {
                await _localizacionService.RenombrarAsync(item.Id, nuevo);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorLocalizaciones(ex.Message, null, item);
                return;
            }
            catch (Exception)
            {
                MostrarErrorLocalizaciones("No se pudo renombrar la localización. Inténtalo de nuevo.", null, item);
                return;
            }

            LimpiarErrorLocalizaciones();
            await CargarLocalizacionesAsync();
            MostrarAvisoLocalizaciones($"«{anterior}» ahora se llama «{nuevo}».");
        }

        private void PedirDesactivarLocalizacion(LocalizacionGestionViewModel item)
        {
            Dialogo.Confirmar(
                $"¿Desactivar «{item.Nombre}»?",
                "Dejará de ofrecerse al vender y al actualizar precios.",
                "Los productos, las ventas y los precios de esa localización se conservan; puedes reactivarla cuando quieras.",
                "Sí, desactivar",
                () => DesactivarLocalizacionAsync(item));
        }

        private async Task DesactivarLocalizacionAsync(LocalizacionGestionViewModel item)
        {
            LimpiarErrorLocalizaciones();
            LimpiarAvisoLocalizaciones();
            try
            {
                await _localizacionService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorLocalizaciones(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorLocalizaciones("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            await CargarLocalizacionesAsync();
            MostrarAvisoLocalizaciones($"«{item.Nombre}» ya no aparece al vender; puedes reactivarla cuando quieras.");
        }

        private async Task ReactivarLocalizacionAsync(LocalizacionGestionViewModel item)
        {
            LimpiarErrorLocalizaciones();
            LimpiarAvisoLocalizaciones();
            try
            {
                await _localizacionService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorLocalizaciones(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorLocalizaciones("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            await CargarLocalizacionesAsync();
            MostrarAvisoLocalizaciones($"«{item.Nombre}» vuelve a estar disponible al vender.");
        }

        private void PedirEstablecerBase(LocalizacionGestionViewModel item)
        {
            Dialogo.Confirmar(
                $"¿Hacer principal «{item.Nombre}»?",
                "Será la localización que se elige al abrir Vender y la que se copia al agregar una región nueva.",
                "Las ventas ya registradas conservan su localización original.",
                "Sí, hacer principal",
                () => EstablecerBaseAsync(item));
        }

        private async Task EstablecerBaseAsync(LocalizacionGestionViewModel item)
        {
            LimpiarErrorLocalizaciones();
            LimpiarAvisoLocalizaciones();
            try
            {
                await _localizacionService.EstablecerBaseAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorLocalizaciones(ex.Message);
                return;
            }
            catch (Exception)
            {
                MostrarErrorLocalizaciones("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            await CargarLocalizacionesAsync();
            MostrarAvisoLocalizaciones($"«{item.Nombre}» es ahora la localización principal.");
        }

        // ===== Respaldos =====

        private async Task CrearRespaldoAsync()
        {
            try
            {
                string ruta = await _respaldoService.CrearRespaldoAsync();
                await CargarRespaldosAsync();
                Dialogo.Exito(
                    "Respaldo creado",
                    "Se guardó una copia completa de la base de datos.",
                    ruta);
            }
            catch (ReglaNegocioException ex)
            {
                Dialogo.Error("No se pudo crear el respaldo", ex.Message, string.Empty);
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo crear el respaldo",
                    "Revisa que la carpeta de respaldos esté disponible e inténtalo de nuevo.",
                    _carpetaRespaldos);
            }
        }

        private void AbrirCarpetaRespaldos()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_carpetaRespaldos))
                    return;

                Directory.CreateDirectory(_carpetaRespaldos);
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{_carpetaRespaldos}\"",
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo abrir la carpeta",
                    "Abre la ruta manualmente desde el Explorador de Windows.",
                    _carpetaRespaldos);
            }
        }

        // ===== Telegram =====

        private async Task GuardarTelegramAsync()
        {
            LimpiarErrorTelegram();
            var ids = new List<long>();
            string chats = _telegramChatsTexto ?? string.Empty;
            foreach (string parte in chats.Split(
                new[] { '\r', '\n', ',', ';', ' ' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                string limpio = parte.Trim();
                if (limpio.Length == 0)
                    continue;
                if (!long.TryParse(limpio, NumberStyles.Integer, CultureInfo.InvariantCulture, out long id))
                {
                    MostrarErrorTelegram(
                        $"«{limpio}» no es un chat válido. Escribe solo números, uno por línea o separados por coma.",
                        nameof(ErrorChatsTelegram));
                    return;
                }
                if (!ids.Contains(id))
                    ids.Add(id);
            }

            string token = _telegramToken.Trim();
            if (_telegramActivo && token.Length == 0)
            {
                MostrarErrorTelegram("Escribe el token del bot o desactiva el bot.", nameof(ErrorTokenTelegram));
                return;
            }
            if (_telegramActivo && ids.Count == 0)
            {
                MostrarErrorTelegram("Agrega al menos un chat permitido o desactiva el bot.", nameof(ErrorChatsTelegram));
                return;
            }

            try
            {
                await _telegramStore.GuardarAsync(new ConfiguracionTelegram
                {
                    Activo = _telegramActivo,
                    Token = token,
                    ChatsPermitidos = ids
                });
            }
            catch (Exception)
            {
                MostrarErrorTelegram("No se pudo guardar la configuración en este equipo. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorTelegram();
            _telegramToken = token;
            Avisar(nameof(TelegramToken));

            Dialogo.Exito(
                "Configuración de Telegram guardada",
                "El bot revisa los cambios en menos de un minuto.",
                _telegramActivo
                    ? "Solo los chats de la lista pueden usar el bot."
                    : "El bot quedó desactivado.");
        }

        // ===== Mensajes =====

        private void MostrarErrorNegocio(string mensaje, string? campo = null)
        {
            _errorNombreNegocio = campo == nameof(ErrorNombreNegocio);
            _errorMoneda = campo == nameof(ErrorMoneda);
            _errorNegocio = mensaje;
            _tieneErrorNegocio = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorNegocio));
            Avisar(nameof(TieneErrorNegocio));
            Avisar(nameof(ErrorNombreNegocio));
            Avisar(nameof(ErrorMoneda));
        }

        private void LimpiarErrorNegocio() => MostrarErrorNegocio(string.Empty);

        private void MostrarErrorMetodos(string mensaje, string? campo = null, MetodoPagoGestionViewModel? item = null)
        {
            _errorNuevoMetodo = campo == nameof(ErrorNuevoMetodo);
            foreach (var metodo in MetodosPago)
                metodo.ErrorNombre = ReferenceEquals(metodo, item);

            _errorMetodos = mensaje;
            _tieneErrorMetodos = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorMetodos));
            Avisar(nameof(TieneErrorMetodos));
            Avisar(nameof(ErrorNuevoMetodo));
        }

        private void LimpiarErrorMetodos() => MostrarErrorMetodos(string.Empty);

        private void MostrarAvisoMetodos(string mensaje)
        {
            _avisoMetodos = mensaje;
            _tieneAvisoMetodos = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(AvisoMetodos));
            Avisar(nameof(TieneAvisoMetodos));
        }

        private void LimpiarAvisoMetodos() => MostrarAvisoMetodos(string.Empty);

        private void MostrarErrorLocalizaciones(string mensaje, string? campo = null, LocalizacionGestionViewModel? item = null)
        {
            _errorNuevaLocalizacion = campo == nameof(ErrorNuevaLocalizacion);
            foreach (var localizacion in Localizaciones)
                localizacion.ErrorNombre = ReferenceEquals(localizacion, item);
            _errorLocalizaciones = mensaje;
            _tieneErrorLocalizaciones = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorLocalizaciones));
            Avisar(nameof(TieneErrorLocalizaciones));
            Avisar(nameof(ErrorNuevaLocalizacion));
        }

        private void LimpiarErrorLocalizaciones() => MostrarErrorLocalizaciones(string.Empty);

        private void MostrarAvisoLocalizaciones(string mensaje)
        {
            _avisoLocalizaciones = mensaje;
            _tieneAvisoLocalizaciones = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(AvisoLocalizaciones));
            Avisar(nameof(TieneAvisoLocalizaciones));
        }

        private void LimpiarAvisoLocalizaciones() => MostrarAvisoLocalizaciones(string.Empty);

        private void MostrarErrorTelegram(string mensaje, string? campo = null)
        {
            _errorTokenTelegram = campo == nameof(ErrorTokenTelegram);
            _errorChatsTelegram = campo == nameof(ErrorChatsTelegram);
            _errorTelegram = mensaje;
            _tieneErrorTelegram = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorTelegram));
            Avisar(nameof(TieneErrorTelegram));
            Avisar(nameof(ErrorTokenTelegram));
            Avisar(nameof(ErrorChatsTelegram));
        }

        private void LimpiarErrorTelegram() => MostrarErrorTelegram(string.Empty);
    }
}
