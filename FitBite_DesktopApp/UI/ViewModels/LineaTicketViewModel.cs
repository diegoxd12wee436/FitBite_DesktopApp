using System.Windows.Media.Imaging;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Una linea del ticket actual: producto, cantidad y subtotal.
    public sealed class LineaTicketViewModel : ObservableObject
    {
        private Func<decimal, string> _formatear;
        private decimal _cantidad;
        private decimal _stockMaximo;

        public LineaTicketViewModel(ProductoVentaViewModel producto, Func<decimal, string> formatear)
        {
            ProductoId = producto.Id;
            Nombre = producto.Nombre;
            PrecioUnitario = producto.PrecioVenta;
            Imagen = producto.Imagen;
            Inicial = producto.Inicial;
            _stockMaximo = producto.StockActual;
            _formatear = formatear;
        }

        public int ProductoId { get; }
        public string Nombre { get; }
        public decimal PrecioUnitario { get; }
        public BitmapImage? Imagen { get; }
        public string Inicial { get; }
        public string PrecioUnitarioTexto => $"{_formatear(PrecioUnitario)} c/u";

        public decimal Cantidad => _cantidad;
        // Se actualiza cuando cambia la moneda en Ajustes.
        public void ActualizarFormateador(Func<decimal, string> formatear)
        {
            _formatear = formatear;
            Avisar(nameof(PrecioUnitarioTexto));
            Avisar(nameof(ImporteTexto));
        }

        public string CantidadTexto => Formato.Cantidad(_cantidad);
        public decimal Importe => Math.Round(PrecioUnitario * _cantidad, 2, MidpointRounding.AwayFromZero);
        public string ImporteTexto => _formatear(Importe);
        public bool PuedeAumentar => _cantidad < _stockMaximo;
        public decimal StockMaximo => _stockMaximo;

        public string NombreMasAccesible => $"Agregar uno de {Nombre}";
        public string NombreMenosAccesible => _cantidad <= 1m
            ? $"Quitar {Nombre} del ticket"
            : $"Quitar uno de {Nombre}";
        public string TextoTooltipMenos => _cantidad <= 1m ? "Quitar del ticket" : "Quitar uno";

        public void FijarCantidad(decimal cantidad)
        {
            if (_cantidad == cantidad)
                return;

            _cantidad = cantidad;
            Avisar(nameof(Cantidad));
            Avisar(nameof(CantidadTexto));
            Avisar(nameof(Importe));
            Avisar(nameof(ImporteTexto));
            Avisar(nameof(PuedeAumentar));
            Avisar(nameof(NombreMenosAccesible));
            Avisar(nameof(TextoTooltipMenos));
        }

        public void FijarStockMaximo(decimal stock)
        {
            if (_stockMaximo == stock)
                return;

            _stockMaximo = stock;
            Avisar(nameof(StockMaximo));
            Avisar(nameof(PuedeAumentar));
        }
    }
}
