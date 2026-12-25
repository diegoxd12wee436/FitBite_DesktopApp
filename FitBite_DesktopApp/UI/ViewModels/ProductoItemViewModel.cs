using System.Windows.Media.Imaging;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un producto en la lista de Productos: datos ya formateados para la localizacion
    // seleccionada y banderas para la vista.
    public sealed class ProductoItemViewModel
    {
        public ProductoItemViewModel(Producto producto, int localizacionId, string simboloMoneda)
        {
            Producto = producto;
            Id = producto.Id;
            Nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "Sin nombre" : producto.Nombre.Trim();
            CategoriaId = producto.CategoriaId;
            CategoriaNombre = string.IsNullOrWhiteSpace(producto.Categoria?.Nombre)
                ? "Sin categoría"
                : producto.Categoria!.Nombre.Trim();

            var precioLocal = producto.ObtenerPrecioLocalizacion(localizacionId);
            TienePrecioLocalizacion = precioLocal != null;
            DisponibleEnLocalizacion = precioLocal?.Disponible ?? false;
            PrecioVenta = precioLocal?.Precio ?? 0m;
            CostoUnitario = precioLocal?.Costo ?? 0m;

            StockActual = Math.Round(producto.StockActual, 2, MidpointRounding.AwayFromZero);
            StockMinimo = Math.Round(producto.StockMinimo, 2, MidpointRounding.AwayFromZero);
            UnidadMedida = string.IsNullOrWhiteSpace(producto.UnidadMedida) ? null : producto.UnidadMedida.Trim();
            ImagenRuta = string.IsNullOrWhiteSpace(producto.ImagenRuta) ? null : producto.ImagenRuta;
            Activo = producto.Activo;
            Imagen = Imagenes.Cargar(ImagenRuta);
            Inicial = Nombre.Length > 0 ? Nombre[..1].ToUpperInvariant() : "?";

            PrecioTexto = TienePrecioLocalizacion ? Formato.Moneda(PrecioVenta, simboloMoneda) : "—";
            CostoTexto = TienePrecioLocalizacion ? Formato.Moneda(CostoUnitario, simboloMoneda) : "—";
            StockTexto = CalcularStockTexto();
            StockDetalleTexto = CalcularStockDetalle();
            UnidadTexto = UnidadAporta(UnidadMedida) ? $"Se mide en {UnidadMedida}" : string.Empty;
        }

        // "Unidad" es el valor por defecto: no aporta nada repetirlo en cada fila.
        private static bool UnidadAporta(string? unidad) =>
            unidad is not null
            && !unidad.Equals("Unidad", StringComparison.OrdinalIgnoreCase)
            && !unidad.Equals("Unidades", StringComparison.OrdinalIgnoreCase);

        public Producto Producto { get; }
        public int Id { get; }
        public string Nombre { get; }
        public int CategoriaId { get; }
        public string CategoriaNombre { get; }
        public bool TienePrecioLocalizacion { get; }
        public bool DisponibleEnLocalizacion { get; }
        public decimal PrecioVenta { get; }
        public decimal CostoUnitario { get; }
        public decimal StockActual { get; }
        public decimal StockMinimo { get; }
        public string? UnidadMedida { get; }
        public string UnidadTexto { get; }
        public bool TieneUnidad => UnidadTexto.Length > 0;
        public string EstadoTexto => !Activo
            ? "Inactivo"
            : DisponibleEnLocalizacion
                ? "Activo"
                : "No disponible";
        public string? ImagenRuta { get; }
        public bool Activo { get; }
        public BitmapImage? Imagen { get; }
        public string Inicial { get; }
        public string PrecioTexto { get; }
        public string CostoTexto { get; }
        public string StockTexto { get; }
        public string StockDetalleTexto { get; }

        public bool EsActivo => Activo;
        public bool EsInactivo => !Activo;
        public bool EsNoDisponible => Activo && !DisponibleEnLocalizacion;
        public bool EsAgotado => StockActual <= 0;
        public bool EsStockBajo => StockActual > 0 && StockActual <= StockMinimo;

        public string NombreEditarAccesible => $"Editar {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar {Nombre}";

        private string CalcularStockTexto()
        {
            string cantidad = Formato.Cantidad(StockActual);
            // La unidad generica no se repite: el stock queda como "16" o "16 Libra".
            return UnidadAporta(UnidadMedida) ? $"{cantidad} {UnidadMedida}" : cantidad;
        }

        private string CalcularStockDetalle()
        {
            if (EsAgotado)
                return "Agotado";
            if (EsStockBajo)
                return $"Stock bajo · mín. {Formato.Cantidad(StockMinimo)}";
            return StockMinimo > 0 ? $"Mín. {Formato.Cantidad(StockMinimo)}" : "Sin mínimo";
        }
    }
}
