using System.Collections.ObjectModel;
using System.Globalization;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un movimiento manual de dinero listo para la tabla de Finanzas.
    public sealed class FinanzaMovimientoItemViewModel
    {
        public FinanzaMovimientoItemViewModel(Finanza finanza, string simboloMoneda)
        {
            Id = finanza.Id;
            FechaTexto = Formato.FechaCorta(finanza.Fecha);
            CategoriaNombre = string.IsNullOrWhiteSpace(finanza.CategoriaFinanza?.Nombre)
                ? "Sin categoría"
                : finanza.CategoriaFinanza!.Nombre.Trim();
            Descripcion = string.IsNullOrWhiteSpace(finanza.Descripcion) ? string.Empty : finanza.Descripcion.Trim();
            EsGasto = finanza.Tipo == TipoMovimiento.Gasto;
            EsIngreso = !EsGasto;
            TipoTexto = EsGasto ? "Gasto" : "Ingreso";
            MontoTexto = (EsGasto ? "-" : "+") + Formato.Moneda(finanza.Monto, simboloMoneda);
        }

        public int Id { get; }
        public string FechaTexto { get; }
        public string CategoriaNombre { get; }
        public string Descripcion { get; }
        public bool TieneDescripcion => Descripcion.Length > 0;
        public string DescripcionTexto => TieneDescripcion ? Descripcion : "Sin descripción";
        public bool EsGasto { get; }
        public bool EsIngreso { get; }
        public string TipoTexto { get; }
        public string MontoTexto { get; }
        public string NombreAccesible => $"{TipoTexto} de {CategoriaNombre}, {MontoTexto}, {FechaTexto}";
    }

    // Una categoria de finanzas en el panel de gestion (gasto o ingreso).
    public sealed class CategoriaFinanzaGestionViewModel : ObservableObject
    {
        private bool _enEdicion;
        private string _nombreEditable;
        private bool _errorNombre;

        public CategoriaFinanzaGestionViewModel(int id, string nombre, TipoMovimiento tipo, bool activa)
        {
            Id = id;
            Nombre = nombre;
            Tipo = tipo;
            Activa = activa;
            _nombreEditable = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }
        public TipoMovimiento Tipo { get; }
        public bool Activa { get; }

        public bool EsGasto => Tipo == TipoMovimiento.Gasto;
        public bool EsIngreso => !EsGasto;
        public string TipoTexto => EsGasto ? "Gasto" : "Ingreso";
        public bool EsActiva => Activa;
        public bool EsInactiva => !Activa;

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

        public string NombreRenombrarAccesible => $"Renombrar categoría {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar categoría {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar categoría {Nombre}";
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

    // Pantalla Finanzas: resumen por periodo, movimientos manuales y categorias.
    public sealed class FinanzasViewModel : ObservableObject
    {
        private readonly FinanzaService _finanzaService;
        private readonly CategoriaFinanzaService _categoriaService;
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly LocalizacionService _localizacionService;

        private string _simboloMoneda = "$";
        private bool _inicializado;
        private bool _cargando = true;
        private bool _cargandoLocalizacionesFiltro;
        private OpcionComboViewModel? _localizacionFiltroSeleccionada;
        private PeriodoResumen _periodo = PeriodoResumen.Diario;
        private DateOnly _fechaReferencia = DateOnly.FromDateTime(DateTime.Now);
        private ResumenFinanzas? _resumen;
        private int _versionCarga;
        private int _versionCategoriasFormulario;

        private string _rangoTexto = string.Empty;
        private string _resumenVentasTexto = "$0";
        private string _resumenIngresosExtraTexto = "$0";
        private string _resumenGastosTexto = "$0";
        private string _resumenBalanceTexto = "$0";
        private bool _balanceNegativo;
        private string _resumenMovimientos = string.Empty;

        // Formulario de nuevo movimiento
        private bool _formularioVisible;
        private TipoMovimiento _tipoFormulario = TipoMovimiento.Gasto;
        private bool _cargandoCategoriasFormulario;
        private OpcionComboViewModel? _categoriaSeleccionada;
        private string _montoTexto = string.Empty;
        private string _fechaTexto = string.Empty;
        private string _descripcion = string.Empty;
        private string _errorFormulario = string.Empty;
        private bool _tieneErrorFormulario;
        private bool _errorCategoria;
        private bool _errorMonto;
        private bool _errorFecha;

        // Panel de categorias
        private bool _categoriasVisible;
        private string _nuevaCategoriaNombre = string.Empty;
        private OpcionComboViewModel? _tipoNuevaCategoriaSeleccionado;
        private string _errorCategorias = string.Empty;
        private bool _tieneErrorCategorias;
        private bool _errorNuevaCategoria;
        private string _avisoCategorias = string.Empty;
        private bool _tieneAvisoCategorias;

        public FinanzasViewModel(
            FinanzaService finanzaService,
            CategoriaFinanzaService categoriaService,
            ConfiguracionNegocioService configuracionService,
            LocalizacionService localizacionService)
        {
            _finanzaService = finanzaService;
            _categoriaService = categoriaService;
            _configuracionService = configuracionService;
            _localizacionService = localizacionService;

            LocalizacionesFiltro.Add(new OpcionComboViewModel(0, "Todas las localizaciones"));
            _localizacionFiltroSeleccionada = LocalizacionesFiltro[0];

            Periodos.Add(new PestanaViewModel("diario", "Diario"));
            Periodos.Add(new PestanaViewModel("semanal", "Semanal"));
            Periodos.Add(new PestanaViewModel("mensual", "Mensual"));
            Periodos.Add(new PestanaViewModel("anual", "Anual"));
            Periodos[0].FijarSeleccionada(true);

            TiposFormulario.Add(new PestanaViewModel("gasto", "Gasto"));
            TiposFormulario.Add(new PestanaViewModel("ingreso", "Ingreso"));
            TiposFormulario[0].FijarSeleccionada(true);

            OpcionesTipoCategoria.Add(new OpcionComboViewModel(0, "Gasto"));
            OpcionesTipoCategoria.Add(new OpcionComboViewModel(1, "Ingreso"));
            _tipoNuevaCategoriaSeleccionado = OpcionesTipoCategoria[0];

            SeleccionarPeriodoCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarPeriodo(pestana);
            });
            PeriodoAnteriorCommand = new RelayCommand(_ => MoverFecha(-1));
            PeriodoSiguienteCommand = new RelayCommand(_ => MoverFecha(1));
            IrAHoyCommand = new RelayCommand(_ => IrAHoy());
            NuevoMovimientoCommand = new AsyncRelayCommand(_ => AbrirFormularioAsync());
            CerrarFormularioCommand = new RelayCommand(_ => CerrarFormulario());
            SeleccionarTipoFormularioCommand = new RelayCommand(p =>
            {
                if (p is PestanaViewModel pestana)
                    SeleccionarTipoFormulario(pestana.Clave == "ingreso" ? TipoMovimiento.Ingreso : TipoMovimiento.Gasto);
            });
            GuardarMovimientoCommand = new AsyncRelayCommand(_ => GuardarMovimientoAsync());

            AbrirCategoriasCommand = new AsyncRelayCommand(_ => AbrirCategoriasAsync());
            CerrarCategoriasCommand = new RelayCommand(_ => CerrarCategorias());
            AgregarCategoriaCommand = new AsyncRelayCommand(_ => AgregarCategoriaAsync());
            IniciarRenombrarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaFinanzaGestionViewModel item)
                    IniciarRenombrarCategoria(item);
            });
            GuardarNombreCategoriaCommand = new AsyncRelayCommand(p =>
                p is CategoriaFinanzaGestionViewModel item ? GuardarNombreCategoriaAsync(item) : Task.CompletedTask);
            CancelarRenombrarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaFinanzaGestionViewModel item)
                {
                    item.CancelarEdicion();
                    LimpiarErrorCategorias();
                }
            });
            PedirDesactivarCategoriaCommand = new RelayCommand(p =>
            {
                if (p is CategoriaFinanzaGestionViewModel item && item.Activa)
                    PedirDesactivarCategoria(item);
            });
            ReactivarCategoriaCommand = new AsyncRelayCommand(p =>
                p is CategoriaFinanzaGestionViewModel item ? ReactivarCategoriaAsync(item) : Task.CompletedTask);
        }

        public ObservableCollection<PestanaViewModel> Periodos { get; } = new();
        public ObservableCollection<FinanzaMovimientoItemViewModel> Movimientos { get; } = new();
        public ObservableCollection<PestanaViewModel> TiposFormulario { get; } = new();
        public ObservableCollection<OpcionComboViewModel> CategoriasFormulario { get; } = new();
        public ObservableCollection<CategoriaFinanzaGestionViewModel> CategoriasGestion { get; } = new();
        public ObservableCollection<OpcionComboViewModel> OpcionesTipoCategoria { get; } = new();
        public ObservableCollection<OpcionComboViewModel> LocalizacionesFiltro { get; } = new();

        public RelayCommand SeleccionarPeriodoCommand { get; }
        public RelayCommand PeriodoAnteriorCommand { get; }
        public RelayCommand PeriodoSiguienteCommand { get; }
        public RelayCommand IrAHoyCommand { get; }
        public AsyncRelayCommand NuevoMovimientoCommand { get; }
        public RelayCommand CerrarFormularioCommand { get; }
        public RelayCommand SeleccionarTipoFormularioCommand { get; }
        public AsyncRelayCommand GuardarMovimientoCommand { get; }
        public AsyncRelayCommand AbrirCategoriasCommand { get; }
        public RelayCommand CerrarCategoriasCommand { get; }
        public AsyncRelayCommand AgregarCategoriaCommand { get; }
        public RelayCommand IniciarRenombrarCategoriaCommand { get; }
        public AsyncRelayCommand GuardarNombreCategoriaCommand { get; }
        public RelayCommand CancelarRenombrarCategoriaCommand { get; }
        public RelayCommand PedirDesactivarCategoriaCommand { get; }
        public AsyncRelayCommand ReactivarCategoriaCommand { get; }

        public DialogoViewModel Dialogo { get; } = new();

        // ===== Resumen =====

        public string SimboloMoneda => _simboloMoneda;
        public bool Cargando => _cargando;
        public string RangoTexto => _rangoTexto;

        // Filtro por localizacion: solo afecta a las ventas; gastos e ingresos manuales son del negocio.
        public OpcionComboViewModel? LocalizacionFiltroSeleccionada
        {
            get => _localizacionFiltroSeleccionada;
            set
            {
                if (ReferenceEquals(_localizacionFiltroSeleccionada, value)
                    || (value != null && _localizacionFiltroSeleccionada?.Id == value.Id))
                    return;

                _localizacionFiltroSeleccionada = value;
                Avisar(nameof(LocalizacionFiltroSeleccionada));
                Avisar(nameof(FiltroLocalizacionActivo));
                Avisar(nameof(NotaFiltroLocalizacion));
                Avisar(nameof(NotaFiltroLocalizacionVisible));

                if (_inicializado && !_cargandoLocalizacionesFiltro)
                    _ = CargarPeriodoAsync(mostrarCargando: true);
            }
        }

        public bool FiltroLocalizacionActivo => (_localizacionFiltroSeleccionada?.Id ?? 0) > 0;

        public string NotaFiltroLocalizacion => FiltroLocalizacionActivo
            ? $"Solo ventas de {_localizacionFiltroSeleccionada!.Nombre}; ingresos extra y gastos son del negocio completo."
            : string.Empty;

        public bool NotaFiltroLocalizacionVisible => FiltroLocalizacionActivo;
        public string ResumenVentasTexto => _resumenVentasTexto;
        public string ResumenIngresosExtraTexto => _resumenIngresosExtraTexto;
        public string ResumenGastosTexto => _resumenGastosTexto;
        public string ResumenBalanceTexto => _resumenBalanceTexto;
        public bool BalanceNegativo => _balanceNegativo;
        public string ResumenMovimientos => _resumenMovimientos;

        public bool HayMovimientos => Movimientos.Count > 0;
        public bool SinMovimientos => !_cargando && Movimientos.Count == 0;

        public string ResumenEstado
        {
            get
            {
                if (!_inicializado)
                    return "Cargando...";
                return $"Balance {_resumenBalanceTexto}";
            }
        }

        // ===== Formulario =====

        public bool FormularioVisible => _formularioVisible;
        public bool EsTipoFormularioGasto => _tipoFormulario == TipoMovimiento.Gasto;
        public bool EsTipoFormularioIngreso => !EsTipoFormularioGasto;
        public string TituloFormulario => EsTipoFormularioGasto ? "Nuevo gasto" : "Nuevo ingreso";
        public string SubtituloFormulario => EsTipoFormularioGasto
            ? "Gasto: sale dinero del negocio (compra, alquiler, servicios)."
            : "Ingreso extra: entra dinero que no es una venta (por ejemplo un encargo por adelantado).";

        public OpcionComboViewModel? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set
            {
                if (ReferenceEquals(_categoriaSeleccionada, value))
                    return;

                _categoriaSeleccionada = value;
                Avisar();
                Avisar(nameof(MostrarPlaceholderCategoria));
            }
        }

        public bool MostrarPlaceholderCategoria => _categoriaSeleccionada == null;
        public bool SinCategoriasFormulario => !_cargandoCategoriasFormulario && CategoriasFormulario.Count == 0;
        public string MensajeSinCategoriasFormulario => EsTipoFormularioGasto
            ? "No hay categorías de gasto activas. Cierra y créalas en «Categorías»."
            : "No hay categorías de ingreso activas. Cierra y créalas en «Categorías».";

        public string MontoTexto
        {
            get => _montoTexto;
            set
            {
                string limpio = Formato.LimpiarNumero(value);
                if (_montoTexto == limpio)
                {
                    if (!string.Equals(value, limpio, StringComparison.Ordinal))
                        Avisar();
                    return;
                }

                _montoTexto = limpio;
                Avisar();
            }
        }

        public string FechaTexto
        {
            get => _fechaTexto;
            set
            {
                string limpio = Formato.LimpiarFecha(value);
                if (_fechaTexto == limpio)
                {
                    if (!string.Equals(value, limpio, StringComparison.Ordinal))
                        Avisar();
                    return;
                }

                _fechaTexto = limpio;
                Avisar();
            }
        }

        public string Descripcion
        {
            get => _descripcion;
            set => PonSiCambia(ref _descripcion, value ?? string.Empty);
        }

        public string ErrorFormulario => _errorFormulario;
        public bool TieneErrorFormulario => _tieneErrorFormulario;
        public bool ErrorCategoria => _errorCategoria;
        public bool ErrorMonto => _errorMonto;
        public bool ErrorFecha => _errorFecha;

        // ===== Panel de categorias =====

        public bool CategoriasVisible => _categoriasVisible;
        public bool SinCategoriasGestion => CategoriasGestion.Count == 0;

        public string NuevaCategoriaNombre
        {
            get => _nuevaCategoriaNombre;
            set
            {
                string nuevo = value ?? string.Empty;
                if (!PonSiCambia(ref _nuevaCategoriaNombre, nuevo))
                    return;
                Avisar(nameof(MostrarPlaceholderNuevaCategoria));
            }
        }

        public bool MostrarPlaceholderNuevaCategoria => _nuevaCategoriaNombre.Length == 0;

        public OpcionComboViewModel? TipoNuevaCategoriaSeleccionado
        {
            get => _tipoNuevaCategoriaSeleccionado;
            set => PonSiCambia(ref _tipoNuevaCategoriaSeleccionado, value);
        }

        public string ErrorCategorias => _errorCategorias;
        public bool TieneErrorCategorias => _tieneErrorCategorias;
        public bool ErrorNuevaCategoria => _errorNuevaCategoria;
        public string AvisoCategorias => _avisoCategorias;
        public bool TieneAvisoCategorias => _tieneAvisoCategorias;

        // ===== Carga de datos =====

        public async Task RefrescarAsync()
        {
            await CargarLocalizacionesFiltroAsync();

            try
            {
                var configuracion = await _configuracionService.ObtenerAsync();
                _simboloMoneda = string.IsNullOrWhiteSpace(configuracion.Moneda)
                    ? "$"
                    : configuracion.Moneda.Trim();
                Avisar(nameof(SimboloMoneda));
            }
            catch
            {
                // Si falla la configuracion se conserva el simbolo anterior.
            }

            bool cargado = await CargarPeriodoAsync(mostrarCargando: true);
            if (cargado)
            {
                _inicializado = true;
                Avisar(nameof(ResumenEstado));
            }
        }

        private async Task CargarLocalizacionesFiltroAsync()
        {
            int seleccionadaPrevia = _localizacionFiltroSeleccionada?.Id ?? 0;
            try
            {
                var localizaciones = await _localizacionService.ObtenerTodasAsync(soloActivas: true);
                _cargandoLocalizacionesFiltro = true;
                try
                {
                    LocalizacionesFiltro.Clear();
                    LocalizacionesFiltro.Add(new OpcionComboViewModel(0, "Todas las localizaciones"));
                    foreach (var localizacion in localizaciones)
                        LocalizacionesFiltro.Add(new OpcionComboViewModel(localizacion.Id, localizacion.Nombre));

                    _localizacionFiltroSeleccionada = LocalizacionesFiltro.FirstOrDefault(l => l.Id == seleccionadaPrevia)
                        ?? LocalizacionesFiltro[0];
                    Avisar(nameof(LocalizacionFiltroSeleccionada));
                    Avisar(nameof(FiltroLocalizacionActivo));
                    Avisar(nameof(NotaFiltroLocalizacion));
                    Avisar(nameof(NotaFiltroLocalizacionVisible));
                }
                finally
                {
                    _cargandoLocalizacionesFiltro = false;
                }
            }
            catch
            {
                // Si falla la lista de localizaciones queda la opcion "Todas".
            }
        }

        private async Task<bool> CargarPeriodoAsync(bool mostrarCargando)
        {
            int version = ++_versionCarga;

            if (mostrarCargando)
            {
                _cargando = true;
                Avisar(nameof(Cargando));
                Avisar(nameof(SinMovimientos));
            }

            try
            {
                int? localizacionId = _localizacionFiltroSeleccionada?.Id is > 0
                    ? _localizacionFiltroSeleccionada!.Id
                    : null;
                var resumen = await _finanzaService.ObtenerResumenAsync(_periodo, _fechaReferencia, localizacionId);
                var movimientos = await _finanzaService.VerMovimientosFinanzasAsync(_periodo, _fechaReferencia);
                if (version != _versionCarga)
                    return false;

                AplicarResumen(resumen, movimientos);
                return true;
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                if (version == _versionCarga)
                    Dialogo.Error("No se pudo cargar Finanzas", ex.Message, string.Empty);
                return false;
            }
            catch (Exception)
            {
                if (version == _versionCarga)
                    Dialogo.Error(
                        "No se pudo cargar Finanzas",
                        "Revisa la base de datos y vuelve a intentarlo.",
                        string.Empty);
                return false;
            }
            finally
            {
                if (version == _versionCarga)
                {
                    _cargando = false;
                    Avisar(nameof(Cargando));
                    Avisar(nameof(SinMovimientos));
                }
            }
        }

        private void AplicarResumen(ResumenFinanzas resumen, List<Finanza> movimientos)
        {
            _resumen = resumen;
            _rangoTexto = _periodo switch
            {
                PeriodoResumen.Semanal => Formato.RangoSemanal(resumen.Desde, resumen.Hasta),
                PeriodoResumen.Mensual => Formato.RangoMensual(resumen.Desde),
                PeriodoResumen.Anual => Formato.RangoAnual(resumen.Desde),
                _ => Formato.FechaCorta(resumen.Desde)
            };

            _resumenVentasTexto = Formato.Moneda(resumen.TotalVentas, _simboloMoneda);
            _resumenIngresosExtraTexto = Formato.Moneda(resumen.TotalIngresosExtra, _simboloMoneda);
            _resumenGastosTexto = Formato.Moneda(resumen.TotalGastos, _simboloMoneda);
            _resumenBalanceTexto = Formato.MonedaConSigno(resumen.Balance, _simboloMoneda);
            _balanceNegativo = resumen.Balance < 0;

            Movimientos.Clear();
            foreach (var movimiento in movimientos)
                Movimientos.Add(new FinanzaMovimientoItemViewModel(movimiento, _simboloMoneda));

            _resumenMovimientos = Movimientos.Count == 1 ? "1 movimiento" : $"{Movimientos.Count} movimientos";

            Avisar(nameof(RangoTexto));
            Avisar(nameof(ResumenVentasTexto));
            Avisar(nameof(ResumenIngresosExtraTexto));
            Avisar(nameof(ResumenGastosTexto));
            Avisar(nameof(ResumenBalanceTexto));
            Avisar(nameof(BalanceNegativo));
            Avisar(nameof(ResumenMovimientos));
            Avisar(nameof(HayMovimientos));
            Avisar(nameof(SinMovimientos));
            Avisar(nameof(ResumenEstado));
        }

        private void SeleccionarPeriodo(PestanaViewModel pestana)
        {
            PeriodoResumen periodo = pestana.Clave switch
            {
                "semanal" => PeriodoResumen.Semanal,
                "mensual" => PeriodoResumen.Mensual,
                "anual" => PeriodoResumen.Anual,
                _ => PeriodoResumen.Diario
            };

            if (_periodo == periodo)
                return;

            _periodo = periodo;
            foreach (var item in Periodos)
                item.FijarSeleccionada(ReferenceEquals(item, pestana));

            _ = CargarPeriodoAsync(mostrarCargando: true);
        }

        private void MoverFecha(int direccion)
        {
            _fechaReferencia = _periodo switch
            {
                PeriodoResumen.Semanal => _fechaReferencia.AddDays(7 * direccion),
                PeriodoResumen.Mensual => _fechaReferencia.AddMonths(direccion),
                PeriodoResumen.Anual => _fechaReferencia.AddYears(direccion),
                _ => _fechaReferencia.AddDays(direccion)
            };

            _ = CargarPeriodoAsync(mostrarCargando: true);
        }

        private void IrAHoy()
        {
            _fechaReferencia = DateOnly.FromDateTime(DateTime.Now);
            _ = CargarPeriodoAsync(mostrarCargando: true);
        }

        // ===== Formulario de nuevo movimiento =====

        private async Task AbrirFormularioAsync()
        {
            LimpiarErrorFormulario();
            _montoTexto = string.Empty;
            _fechaTexto = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            _descripcion = string.Empty;

            Avisar(nameof(MontoTexto));
            Avisar(nameof(FechaTexto));
            Avisar(nameof(Descripcion));

            _tipoFormulario = TipoMovimiento.Gasto;
            foreach (var item in TiposFormulario)
                item.FijarSeleccionada(item.Clave == "gasto");
            _categoriaSeleccionada = null;
            CategoriasFormulario.Clear();
            Avisar(nameof(CategoriaSeleccionada));
            Avisar(nameof(MostrarPlaceholderCategoria));
            AvisarTipoFormulario();

            _formularioVisible = true;
            Avisar(nameof(FormularioVisible));

            await CargarCategoriasFormularioAsync();
        }

        private void CerrarFormulario()
        {
            if (!_formularioVisible)
                return;

            _formularioVisible = false;
            Avisar(nameof(FormularioVisible));
        }

        private void SeleccionarTipoFormulario(TipoMovimiento tipo)
        {
            if (_tipoFormulario == tipo)
                return;

            _tipoFormulario = tipo;
            foreach (var item in TiposFormulario)
                item.FijarSeleccionada(item.Clave == (tipo == TipoMovimiento.Ingreso ? "ingreso" : "gasto"));

            _categoriaSeleccionada = null;
            CategoriasFormulario.Clear();
            Avisar(nameof(CategoriaSeleccionada));
            Avisar(nameof(MostrarPlaceholderCategoria));
            AvisarTipoFormulario();

            _ = CargarCategoriasFormularioAsync();
        }

        private void AvisarTipoFormulario()
        {
            Avisar(nameof(EsTipoFormularioGasto));
            Avisar(nameof(EsTipoFormularioIngreso));
            Avisar(nameof(TituloFormulario));
            Avisar(nameof(SubtituloFormulario));
            Avisar(nameof(MensajeSinCategoriasFormulario));
        }

        private async Task CargarCategoriasFormularioAsync()
        {
            int version = ++_versionCategoriasFormulario;
            _cargandoCategoriasFormulario = true;
            Avisar(nameof(SinCategoriasFormulario));

            try
            {
                var categorias = await _categoriaService.ObtenerTodasAsync(true, _tipoFormulario);
                if (version != _versionCategoriasFormulario)
                    return;

                CategoriasFormulario.Clear();
                foreach (var categoria in categorias)
                    CategoriasFormulario.Add(new OpcionComboViewModel(categoria.Id, categoria.Nombre));
            }
            catch
            {
                if (version == _versionCategoriasFormulario)
                    CategoriasFormulario.Clear();
            }
            finally
            {
                if (version == _versionCategoriasFormulario)
                {
                    _cargandoCategoriasFormulario = false;
                    Avisar(nameof(SinCategoriasFormulario));
                    Avisar(nameof(MensajeSinCategoriasFormulario));
                }
            }
        }

        private async Task GuardarMovimientoAsync()
        {
            LimpiarErrorFormulario();

            if (_categoriaSeleccionada is null)
            {
                MostrarErrorFormulario("Selecciona una categoría.", nameof(ErrorCategoria));
                return;
            }

            decimal? monto = Formato.ParsearMonto(_montoTexto);
            if (monto is null)
            {
                MostrarErrorFormulario("Escribe un monto válido (por ejemplo 120 o 45.50).", nameof(ErrorMonto));
                return;
            }
            if (monto.Value <= 0)
            {
                MostrarErrorFormulario("El monto debe ser mayor a cero.", nameof(ErrorMonto));
                return;
            }
            if (!Formato.TryParsearFecha(_fechaTexto, out DateOnly fecha))
            {
                MostrarErrorFormulario("Escribe una fecha válida (dd/mm/aaaa).", nameof(ErrorFecha));
                return;
            }

            bool eraGasto = _tipoFormulario == TipoMovimiento.Gasto;
            var movimiento = new Finanza
            {
                Fecha = fecha,
                Tipo = _tipoFormulario,
                Monto = monto.Value,
                Descripcion = string.IsNullOrWhiteSpace(_descripcion) ? null : _descripcion.Trim(),
                CategoriaFinanzaId = _categoriaSeleccionada.Id
            };
            string nombreCategoria = _categoriaSeleccionada.Nombre;

            try
            {
                await _finanzaService.AgregarMovimientoFinanzaAsync(movimiento);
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
            try
            {
                await CargarPeriodoAsync(mostrarCargando: false);
            }
            catch
            {
                // El movimiento ya quedo guardado; se refleja al volver a abrir el modulo.
            }

            string titulo = eraGasto ? "Gasto registrado" : "Ingreso registrado";
            string mensaje = eraGasto
                ? $"Se registró un gasto de {Formato.Moneda(monto.Value, _simboloMoneda)}."
                : $"Se registró un ingreso extra de {Formato.Moneda(monto.Value, _simboloMoneda)}.";
            string detalle = $"Categoría: {nombreCategoria}. Fecha: {Formato.FechaMedia(fecha)}.";

            if (_resumen != null && (fecha < _resumen.Desde || fecha > _resumen.Hasta))
                detalle += " La fecha está fuera del periodo mostrado; cambia el periodo para verlo en la lista.";

            Dialogo.Exito(titulo, mensaje, detalle);
        }

        // ===== Gestion de categorias =====

        private async Task AbrirCategoriasAsync()
        {
            LimpiarErrorCategorias();
            LimpiarAvisoCategorias();
            _nuevaCategoriaNombre = string.Empty;
            _tipoNuevaCategoriaSeleccionado = OpcionesTipoCategoria[0];
            Avisar(nameof(NuevaCategoriaNombre));
            Avisar(nameof(MostrarPlaceholderNuevaCategoria));
            Avisar(nameof(TipoNuevaCategoriaSeleccionado));

            _categoriasVisible = true;
            Avisar(nameof(CategoriasVisible));

            await RecargarCategoriasGestionAsync();
        }

        private void CerrarCategorias()
        {
            if (!_categoriasVisible)
                return;

            _categoriasVisible = false;
            Avisar(nameof(CategoriasVisible));
            LimpiarAvisoCategorias();
        }

        private async Task RecargarCategoriasGestionAsync()
        {
            try
            {
                var categorias = await _categoriaService.ObtenerTodasAsync(soloActivas: false);
                CategoriasGestion.Clear();
                foreach (var categoria in categorias)
                {
                    CategoriasGestion.Add(new CategoriaFinanzaGestionViewModel(
                        categoria.Id, categoria.Nombre, categoria.Tipo, categoria.Activo));
                }
            }
            catch
            {
                MostrarErrorCategorias("No se pudieron cargar las categorías.");
            }

            Avisar(nameof(SinCategoriasGestion));
        }

        private async Task AgregarCategoriaAsync()
        {
            string nombre = _nuevaCategoriaNombre.Trim();
            if (nombre.Length == 0)
            {
                MostrarErrorCategorias("Escribe el nombre de la categoría.", nameof(ErrorNuevaCategoria));
                return;
            }

            TipoMovimiento tipo = _tipoNuevaCategoriaSeleccionado?.Id == 1
                ? TipoMovimiento.Ingreso
                : TipoMovimiento.Gasto;

            try
            {
                await _categoriaService.AgregarAsync(nombre, tipo);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                MostrarErrorCategorias(ex.Message, nameof(ErrorNuevaCategoria));
                return;
            }
            catch (Exception)
            {
                MostrarErrorCategorias("Ocurrió un error inesperado. Inténtalo de nuevo.");
                return;
            }

            LimpiarErrorCategorias();
            _nuevaCategoriaNombre = string.Empty;
            Avisar(nameof(NuevaCategoriaNombre));
            Avisar(nameof(MostrarPlaceholderNuevaCategoria));
            await RecargarCategoriasGestionAsync();

            MostrarAvisoCategorias(
                $"«{nombre}» ya está disponible para {(tipo == TipoMovimiento.Gasto ? "gastos" : "ingresos extra")}.");
        }

        private void IniciarRenombrarCategoria(CategoriaFinanzaGestionViewModel item)
        {
            foreach (var otra in CategoriasGestion)
            {
                if (!ReferenceEquals(otra, item) && otra.EnEdicion)
                    otra.CancelarEdicion();
            }

            LimpiarErrorCategorias();
            LimpiarAvisoCategorias();
            item.IniciarEdicion();
        }

        private async Task GuardarNombreCategoriaAsync(CategoriaFinanzaGestionViewModel item)
        {
            string nuevo = item.NombreEditable.Trim();
            if (nuevo.Length == 0)
            {
                MostrarErrorCategorias("El nombre de la categoría es obligatorio.", null, item);
                return;
            }
            if (nuevo == item.Nombre)
            {
                item.CancelarEdicion();
                LimpiarErrorCategorias();
                return;
            }

            string anterior = item.Nombre;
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
                MostrarErrorCategorias("Ocurrió un error inesperado. Inténtalo de nuevo.", null, item);
                return;
            }

            LimpiarErrorCategorias();
            await RecargarCategoriasGestionAsync();

            MostrarAvisoCategorias($"«{anterior}» ahora se llama «{nuevo}».");
        }

        private void PedirDesactivarCategoria(CategoriaFinanzaGestionViewModel item)
        {
            string detalle = item.Nombre.Equals("Salarios", StringComparison.OrdinalIgnoreCase)
                ? "Si la desactivas, no podrás registrar pagos a empleados hasta reactivarla."
                : "Los movimientos anteriores conservan su categoría.";

            Dialogo.Confirmar(
                $"¿Desactivar «{item.Nombre}»?",
                "Dejará de aparecer al registrar movimientos nuevos.",
                detalle,
                "Sí, desactivar",
                () => DesactivarCategoriaAsync(item));
        }

        private async Task DesactivarCategoriaAsync(CategoriaFinanzaGestionViewModel item)
        {
            try
            {
                await _categoriaService.DesactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo desactivar la categoría", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo desactivar la categoría",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await RecargarCategoriasGestionAsync();
            MostrarAvisoCategorias($"«{item.Nombre}» ya no está disponible al registrar movimientos; puedes reactivarla desde esta lista.");
        }

        private async Task ReactivarCategoriaAsync(CategoriaFinanzaGestionViewModel item)
        {
            try
            {
                await _categoriaService.ReactivarAsync(item.Id);
            }
            catch (Exception ex) when (ex is ReglaNegocioException or NoEncontradoException)
            {
                Dialogo.Error("No se pudo reactivar la categoría", ex.Message, string.Empty);
                return;
            }
            catch (Exception)
            {
                Dialogo.Error(
                    "No se pudo reactivar la categoría",
                    "Ocurrió un error inesperado. Inténtalo de nuevo.",
                    string.Empty);
                return;
            }

            await RecargarCategoriasGestionAsync();
            MostrarAvisoCategorias($"«{item.Nombre}» vuelve a estar disponible al registrar movimientos.");
        }

        // ===== Mensajes =====

        private void MostrarErrorFormulario(string mensaje, string? campo = null)
        {
            _errorCategoria = campo == nameof(ErrorCategoria);
            _errorMonto = campo == nameof(ErrorMonto);
            _errorFecha = campo == nameof(ErrorFecha);
            _errorFormulario = mensaje;
            _tieneErrorFormulario = !string.IsNullOrWhiteSpace(mensaje);
            Avisar(nameof(ErrorFormulario));
            Avisar(nameof(TieneErrorFormulario));
            Avisar(nameof(ErrorCategoria));
            Avisar(nameof(ErrorMonto));
            Avisar(nameof(ErrorFecha));
        }

        private void LimpiarErrorFormulario() => MostrarErrorFormulario(string.Empty);

        private void MostrarErrorCategorias(string mensaje, string? campo = null, CategoriaFinanzaGestionViewModel? item = null)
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
    }
}
