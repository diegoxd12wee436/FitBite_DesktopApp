namespace FitBite_DesktopApp.Domain
{
    public enum EstadoEncargo
    {
        Pendiente,
        Entregado,
        Cancelado
    }

    // Pedido especial que se hace aparte del catalogo (por ejemplo, un encargo familiar).
    // No descuenta stock porque se elabora o consigue bajo pedido.
    public class Encargo
    {
        public int Id { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string Descripcion { get; set; } = string.Empty;

        public decimal Cantidad { get; set; } = 1m;
        public decimal PrecioTotal { get; set; }

        public DateOnly FechaPedido { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public DateOnly? FechaEntrega { get; set; }
        public string? Notas { get; set; }

        public EstadoEncargo Estado { get; set; } = EstadoEncargo.Pendiente;

        // Ingreso que se crea en Finanzas al entregar (categoria "Encargos").
        public int? FinanzaId { get; set; }
        public Finanza? Finanza { get; set; }
    }
}
