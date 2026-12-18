namespace FitBite_DesktopApp.Domain
{
    // Linea de una venta: que producto se vendio, cuanto y a que precio.
    public class DetalleVenta
    {
        public int Id { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Cantidad { get; set; }
        public decimal SubTotal { get; set; }

        // la venta a la que pertenece este detalle
        public int VentaId { get; set; }
        public Venta? Venta { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }
    }
}
