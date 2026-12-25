namespace FitBite_DesktopApp.Domain
{
    // Costo y precio de venta de un producto en una localizacion.
    // Si Disponible es falso, el producto no se ofrece para vender en esa localizacion.
    public class ProductoLocalizacion
    {
        public int Id { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int LocalizacionId { get; set; }
        public Localizacion? Localizacion { get; set; }

        public decimal Costo { get; set; }
        public decimal Precio { get; set; }
        public bool Disponible { get; set; } = true;
    }
}
