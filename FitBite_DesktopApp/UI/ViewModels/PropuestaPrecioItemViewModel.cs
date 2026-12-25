using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Una fila de la vista previa de actualizacion masiva de precios: el precio nuevo se
    // puede corregir a mano antes de aplicar el cambio.
    public sealed class PropuestaPrecioItemViewModel : ObservableObject
    {
        private string _precioNuevoTexto;
        private bool _errorPrecio;

        public PropuestaPrecioItemViewModel(int productoId, string nombre, decimal costo, decimal precioActual,
            decimal precioNuevo, string simboloMoneda)
        {
            ProductoId = productoId;
            Nombre = nombre;
            Costo = costo;
            PrecioActual = precioActual;
            SimboloMoneda = simboloMoneda;
            CostoTexto = Formato.Moneda(costo, simboloMoneda);
            PrecioActualTexto = Formato.Moneda(precioActual, simboloMoneda);
            _precioNuevoTexto = precioNuevo.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        public int ProductoId { get; }
        public string Nombre { get; }
        public decimal Costo { get; }
        public decimal PrecioActual { get; }
        public string SimboloMoneda { get; }
        public string CostoTexto { get; }
        public string PrecioActualTexto { get; }

        public string PrecioNuevoTexto
        {
            get => _precioNuevoTexto;
            set
            {
                string limpio = Formato.LimpiarNumero(value);
                if (!PonSiCambia(ref _precioNuevoTexto, limpio))
                    return;

                ErrorPrecio = false;
                Avisar(nameof(PrecioNuevo));
                Avisar(nameof(Cambia));
                Avisar(nameof(EstadoTexto));
                Avisar(nameof(EsCambio));
                Avisar(nameof(EsSinCambio));
            }
        }

        public decimal PrecioNuevo => Formato.ParsearMonto(_precioNuevoTexto) ?? 0m;

        public bool ErrorPrecio
        {
            get => _errorPrecio;
            set
            {
                if (PonSiCambia(ref _errorPrecio, value))
                    Avisar(nameof(EstadoTexto));
            }
        }

        public bool PrecioValido => PrecioNuevo > 0m;
        public bool Cambia => PrecioValido && PrecioNuevo != PrecioActual;
        public bool EsCambio => Cambia;
        public bool EsSinCambio => PrecioValido && !Cambia;

        public string EstadoTexto
        {
            get
            {
                if (ErrorPrecio || !PrecioValido)
                    return "Revisa";
                return Cambia ? "Cambia" : "Igual";
            }
        }

        public string NombrePrecioNuevoAccesible => $"Precio nuevo para {Nombre}";
    }
}
