namespace FitBite_DesktopApp.Domain
{
    // Entrada: aumenta el stock (compra, anulacion, stock inicial).
    // Salida: disminuye el stock (venta, merma, regalo, error).
    public enum TipoMovimientoInventario
    {
        Entrada,
        Salida
    }

    public class MovimientoInventario
    {
        public int Id { get; set; }
        public TipoMovimientoInventario Tipo { get; set; }
        public decimal Cantidad { get; set; }
        public string? Motivo { get; set; }
        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }
    }
}
