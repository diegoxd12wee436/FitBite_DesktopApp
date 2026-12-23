using System.Collections.ObjectModel;
using System.Reflection;
using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un atajo de teclado listo para la tabla de Ayuda.
    public sealed class AtajoAyudaItemViewModel
    {
        public AtajoAyudaItemViewModel(string tecla, string accion)
        {
            Tecla = tecla;
            Accion = accion;
        }

        public string Tecla { get; }
        public string Accion { get; }
    }

    // Pantalla Ayuda: guia por pasos, atajos y datos reales del sistema.
    public sealed class AyudaViewModel : ObservableObject
    {
        private readonly ConfiguracionNegocioService _configuracionService;
        private readonly IAlmacenRespaldos _almacenRespaldos;
        private readonly IConfiguracionTelegramStore _telegramStore;
        private readonly string _rutaBaseDatos;

        private bool _inicializado;
        private bool _cargando = true;
        private string _nombreNegocio = "Mi negocio";
        private string _moneda = "$";
        private string _carpetaRespaldos = string.Empty;
        private string _ultimoRespaldoTexto = "Aún no hay respaldos";
        private string _estadoTelegram = "Desactivado";
        private string _resumenEstado = "Cargando...";

        public AyudaViewModel(
            ConfiguracionNegocioService configuracionService,
            IAlmacenRespaldos almacenRespaldos,
            IConfiguracionTelegramStore telegramStore,
            string rutaBaseDatos)
        {
            _configuracionService = configuracionService;
            _almacenRespaldos = almacenRespaldos;
            _telegramStore = telegramStore;
            _rutaBaseDatos = rutaBaseDatos ?? string.Empty;

            Pasos.Add(new PasoAyudaItemViewModel(
                "1", "Registra tus productos",
                "En Productos agrega lo que vendes con su precio, costo y stock. Puedes poner una foto y crear categorías."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "2", "Cobra en Vender",
                "Toca los productos para armar el ticket, elige el método de pago y pulsa Cobrar. El efectivo calcula el cambio."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "3", "Anota encargos especiales",
                "En Encargos guarda pedidos con su abono y fecha de entrega. No descuentan stock del catálogo."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "4", "Cuida tu stock",
                "En Inventario registra entradas, salidas y ajustes. Los productos con stock bajo o agotados se marcan solos."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "5", "Revisa tu dinero",
                "En Finanzas consulta ventas, gastos, ingresos extra y balance por día, semana, mes o año."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "6", "Organiza tu equipo",
                "En Empleados agrega a tu personal, marca su entrada y salida y registra los pagos."));
            Pasos.Add(new PasoAyudaItemViewModel(
                "7", "Deja todo en orden",
                "En Ajustes cambia el nombre del negocio o la moneda, administra los métodos de pago y crea respaldos."));

            Atajos.Add(new AtajoAyudaItemViewModel("F2", "Ir al buscador de Vender desde cualquier módulo."));
            Atajos.Add(new AtajoAyudaItemViewModel("F8", "Cobrar la venta actual en Vender."));
            Atajos.Add(new AtajoAyudaItemViewModel("Enter", "En el buscador agrega el primer producto. En efectivo cobra la venta."));
            Atajos.Add(new AtajoAyudaItemViewModel("Esc", "Cierra el diálogo o formulario abierto, o limpia la búsqueda."));

            Modulos.Add(new ModuloAyudaItemViewModel("Vender", "Cobra productos del catálogo, elige el método de pago y calcula el cambio."));
            Modulos.Add(new ModuloAyudaItemViewModel("Encargos", "Pedidos especiales con abono y fecha de entrega. No descuentan stock."));
            Modulos.Add(new ModuloAyudaItemViewModel("Productos", "Catálogo con precios, costos, categorías, fotos y disponibilidad."));
            Modulos.Add(new ModuloAyudaItemViewModel("Inventario", "Existencias, alertas de stock bajo, entradas, salidas, ajustes e historial."));
            Modulos.Add(new ModuloAyudaItemViewModel("Finanzas", "Ventas, ingresos extra, gastos y balance por día, semana, mes o año."));
            Modulos.Add(new ModuloAyudaItemViewModel("Empleados", "Personal, registro de entrada y salida, y pagos con su gasto en Finanzas."));
            Modulos.Add(new ModuloAyudaItemViewModel("Ajustes", "Nombre del negocio, moneda, métodos de pago, respaldos y bot de Telegram."));
        }

        public ObservableCollection<PasoAyudaItemViewModel> Pasos { get; } = new();
        public ObservableCollection<AtajoAyudaItemViewModel> Atajos { get; } = new();
        public ObservableCollection<ModuloAyudaItemViewModel> Modulos { get; } = new();

        public bool Cargando => _cargando;
        public string NombreNegocio => _nombreNegocio;
        public string Moneda => _moneda;
        public string RutaBaseDatos => _rutaBaseDatos;
        public string CarpetaRespaldos => _carpetaRespaldos;
        public string UltimoRespaldoTexto => _ultimoRespaldoTexto;
        public string EstadoTelegram => _estadoTelegram;
        public string ResumenEstado => _resumenEstado;

        public string VersionApp
        {
            get
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;
                return version == null ? "1.0" : $"{version.Major}.{version.Minor}.{version.Build}";
            }
        }

        public async Task RefrescarAsync()
        {
            _cargando = true;
            Avisar(nameof(Cargando));

            try
            {
                var configuracion = await _configuracionService.ObtenerAsync();
                _nombreNegocio = string.IsNullOrWhiteSpace(configuracion.NombreNegocio)
                    ? "Mi negocio"
                    : configuracion.NombreNegocio.Trim();
                _moneda = string.IsNullOrWhiteSpace(configuracion.Moneda) ? "$" : configuracion.Moneda.Trim();
                _carpetaRespaldos = string.IsNullOrWhiteSpace(configuracion.RutaRespaldo)
                    ? _almacenRespaldos.CarpetaRespaldosPorDefecto
                    : configuracion.RutaRespaldo!.Trim();
            }
            catch
            {
                // Si falla la configuracion se muestran los valores por defecto.
            }

            try
            {
                var respaldos = await _almacenRespaldos.ListarRespaldosAsync(_carpetaRespaldos);
                string? ultimo = respaldos.FirstOrDefault();
                if (string.IsNullOrWhiteSpace(ultimo))
                {
                    _ultimoRespaldoTexto = "Aún no hay respaldos";
                }
                else
                {
                    try
                    {
                        _ultimoRespaldoTexto = System.IO.File.Exists(ultimo)
                            ? Formato.FechaHora(System.IO.File.GetLastWriteTime(ultimo))
                            : System.IO.Path.GetFileName(ultimo);
                    }
                    catch
                    {
                        _ultimoRespaldoTexto = System.IO.Path.GetFileName(ultimo);
                    }
                }
            }
            catch
            {
                _ultimoRespaldoTexto = "No se pudo revisar la carpeta";
            }

            try
            {
                ConfiguracionTelegram? telegrama = await _telegramStore.ObtenerAsync();
                _estadoTelegram = telegrama == null
                    ? "Sin configurar"
                    : telegrama.Activo
                        ? (string.IsNullOrWhiteSpace(telegrama.Token) ? "Activo, sin token" : "Activo")
                        : "Desactivado";
            }
            catch
            {
                _estadoTelegram = "No se pudo leer la configuración";
            }

            _inicializado = true;
            _cargando = false;
            _resumenEstado = "Guía y datos del sistema";
            Avisar(nameof(Cargando));
            Avisar(nameof(NombreNegocio));
            Avisar(nameof(Moneda));
            Avisar(nameof(RutaBaseDatos));
            Avisar(nameof(CarpetaRespaldos));
            Avisar(nameof(UltimoRespaldoTexto));
            Avisar(nameof(EstadoTelegram));
            Avisar(nameof(ResumenEstado));
            Avisar(nameof(Inicializado));
        }

        public bool Inicializado => _inicializado;
    }

    // Un paso de la guia rapida.
    public sealed class PasoAyudaItemViewModel
    {
        public PasoAyudaItemViewModel(string numero, string titulo, string descripcion)
        {
            Numero = numero;
            Titulo = titulo;
            Descripcion = descripcion;
        }

        public string Numero { get; }
        public string Titulo { get; }
        public string Descripcion { get; }
    }

    // Un modulo explicado en la guia de Ayuda.
    public sealed class ModuloAyudaItemViewModel
    {
        public ModuloAyudaItemViewModel(string nombre, string descripcion)
        {
            Nombre = nombre;
            Descripcion = descripcion;
        }

        public string Nombre { get; }
        public string Descripcion { get; }
    }
}
