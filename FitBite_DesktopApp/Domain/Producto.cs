namespace FitBite_DesktopApp.Domain
{
    // Representa un producto o insumo que el negocio vende o usa.
    public class Producto
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }

        // El stock es compartido entre todas las localizaciones.
        public decimal StockActual { get; set; }
        public decimal StockMinimo { get; set; }
        public bool Activo { get; set; } = true;

        // unidad de medida solo para productos que sean insumos
        public string? UnidadMedida { get; set; }

        // Ruta opcional de la foto del producto (se muestra en el POS si existe).
        public string? ImagenRuta { get; set; }

        // relaciones: cada producto pertenece a una categoria
        public int CategoriaId { get; set; }
        public Categoria? Categoria { get; set; }

        // Costo y precio de venta por localizacion (Jinotepe, Managua, etc.).
        public List<ProductoLocalizacion> Localizaciones { get; set; } = new();

        // Precio del producto en una localizacion concreta (null si no tiene precio ahi).
        public ProductoLocalizacion? ObtenerPrecioLocalizacion(int localizacionId) =>
            Localizaciones.FirstOrDefault(l => l.LocalizacionId == localizacionId);

        // Precio de la localizacion principal; si no esta cargada, la primera disponible.
        public ProductoLocalizacion? ObtenerPrecioBase() =>
            Localizaciones.FirstOrDefault(l => l.Localizacion?.EsBase == true)
            ?? Localizaciones.FirstOrDefault();
    }
}
