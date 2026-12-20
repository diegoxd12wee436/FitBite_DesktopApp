namespace FitBite_DesktopApp.Domain
{
    // Representa un producto o insumo que el negocio vende o usa.
    public class Producto
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal PrecioVenta { get; set; } // el precio por el cual es vendido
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
    }
}
