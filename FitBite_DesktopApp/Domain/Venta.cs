namespace FitBite_DesktopApp.Domain
{
    public class Venta
    {
        // Por ahora el metodo de pago es un enum; en la siguiente fase pasa a ser una tabla editable.
        public enum MetodoPago
        {
            Efectivo,
            Tarjeta,
            Transferencia,
            Fiado
        }

        public int Id { get; set; }
        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public decimal Total { get; set; }
        public MetodoPago MetodoPagoVenta { get; set; } = MetodoPago.Efectivo;

        public bool Anulada { get; set; } = false;

        // Un venta tiene muchos detalles (productos vendidos).
        public List<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
    }
}
