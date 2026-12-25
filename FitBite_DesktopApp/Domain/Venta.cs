namespace FitBite_DesktopApp.Domain
{
    public class Venta
    {
        public int Id { get; set; }

        // Fecha sin hora para consultas por dia y reportes;
        // FechaHora guarda el momento exacto para ordenar las ventas del dia.
        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public DateTime FechaHora { get; set; } = DateTime.Now;

        public decimal Total { get; set; }

        // Metodo de pago editable (tabla MetodosPago), no un enum fijo.
        public int MetodoPagoId { get; set; }
        public MetodoPago? MetodoPago { get; set; }

        public bool Anulada { get; set; } = false;

        // Localizacion (region) donde se hizo la venta. Nulo solo en ventas antiguas.
        public int? LocalizacionId { get; set; }
        public Localizacion? Localizacion { get; set; }

        // Una venta tiene muchos detalles (productos vendidos).
        public List<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
    }
}
