using System.Windows.Media.Imaging;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un producto listo para mostrarse en el catalogo del POS, con el precio
    // y la disponibilidad de la localizacion donde se esta vendiendo.
    public sealed class ProductoVentaViewModel : ObservableObject
    {
        private decimal _cantidadEnTicket;

        public ProductoVentaViewModel(Producto producto, int localizacionId, string simboloMoneda)
        {
            Id = producto.Id;
            Nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "Sin nombre" : producto.Nombre.Trim();
            CategoriaId = producto.CategoriaId;

            var precioLocal = producto.ObtenerPrecioLocalizacion(localizacionId);
            PrecioVenta = precioLocal?.Precio ?? 0m;
            DisponibleEnLocalizacion = precioLocal != null && precioLocal.Disponible && PrecioVenta > 0m;

            StockActual = Math.Round(producto.StockActual, 2, MidpointRounding.AwayFromZero);
            StockMinimo = Math.Round(producto.StockMinimo, 2, MidpointRounding.AwayFromZero);
            ImagenRuta = producto.ImagenRuta;
            Imagen = Imagenes.Cargar(producto.ImagenRuta);
            Inicial = Nombre.Length > 0 ? Nombre[..1].ToUpperInvariant() : "?";
            PrecioTexto = DisponibleEnLocalizacion ? Formato.Moneda(PrecioVenta, simboloMoneda) : "No disponible";
            StockTexto = CalcularStockTexto();
        }

        public int Id { get; }
        public string Nombre { get; }
        public int CategoriaId { get; }
        public decimal PrecioVenta { get; }
        public bool DisponibleEnLocalizacion { get; }
        public decimal StockActual { get; }
        public decimal StockMinimo { get; }
        public string? ImagenRuta { get; }
        public BitmapImage? Imagen { get; }
        public string Inicial { get; }
        public string PrecioTexto { get; }
        public string StockTexto { get; }

        public bool EsAgotado => StockActual <= 0;
        public bool EsNoDisponible => !DisponibleEnLocalizacion;
        public bool EsStockBajo => StockActual > 0 && StockActual <= StockMinimo;
        public bool EsDisponible => !EsAgotado && DisponibleEnLocalizacion;

        public decimal CantidadEnTicket => _cantidadEnTicket;
        public bool EstaSeleccionado => _cantidadEnTicket > 0;
        public string CantidadTexto => "×" + Formato.Cantidad(_cantidadEnTicket);
        public string CantidadSimpleTexto => Formato.Cantidad(_cantidadEnTicket);
        public bool MostrarBotonAgregar => !EstaSeleccionado && EsDisponible;
        public bool MostrarInsigniaCantidad => EstaSeleccionado;
        public bool PuedeAgregar => EsDisponible && _cantidadEnTicket < StockActual;

        public string NombreAccesible => EsNoDisponible
            ? $"{Nombre}, no disponible en esta localización"
            : EsAgotado
                ? $"{Nombre}, agotado"
                : EstaSeleccionado
                    ? $"{Nombre}, en el ticket {CantidadTexto}"
                    : $"Agregar {Nombre}";
        public string NombreAccesibleAgregar => $"Agregar {Nombre}";
        public string NombreAccesibleMas => $"Agregar uno de {Nombre}";
        public string NombreAccesibleMenos => _cantidadEnTicket <= 1m
            ? $"Quitar {Nombre} del ticket"
            : $"Quitar uno de {Nombre}";
        public string TextoTooltipQuitar => _cantidadEnTicket <= 1m ? "Quitar del ticket" : "Quitar uno";

        public string TextoTooltip => EsNoDisponible
            ? "No está disponible en esta localización"
            : EsAgotado
                ? "Agotado"
                : EstaSeleccionado
                    ? (PuedeAgregar ? "Agregar uno más" : "Ya no queda más stock")
                    : "Agregar al ticket";

        public void FijarCantidadEnTicket(decimal cantidad)
        {
            if (_cantidadEnTicket == cantidad)
                return;

            _cantidadEnTicket = cantidad;
            Avisar(nameof(CantidadEnTicket));
            Avisar(nameof(EstaSeleccionado));
            Avisar(nameof(CantidadTexto));
            Avisar(nameof(CantidadSimpleTexto));
            Avisar(nameof(MostrarBotonAgregar));
            Avisar(nameof(MostrarInsigniaCantidad));
            Avisar(nameof(PuedeAgregar));
            Avisar(nameof(NombreAccesible));
            Avisar(nameof(NombreAccesibleMas));
            Avisar(nameof(NombreAccesibleMenos));
            Avisar(nameof(TextoTooltipQuitar));
            Avisar(nameof(TextoTooltip));
        }

        private string CalcularStockTexto()
        {
            if (!DisponibleEnLocalizacion)
                return "No disponible aquí";
            if (EsAgotado)
                return "Agotado";

            string cantidad = Formato.Cantidad(StockActual);
            return StockActual == 1m ? "1 disponible" : $"{cantidad} disponibles";
        }
    }
}
