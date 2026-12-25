namespace FitBite_DesktopApp.Domain
{
    // Direccion del dinero: entra (Ingreso) o sale (Gasto).
    public enum TipoMovimiento
    {
        Gasto,
        Ingreso
    }

    // Movimiento manual de dinero (gastos e ingresos extra).
    // Las ventas NO se guardan aqui: se calculan desde la tabla de Ventas para no duplicar.
    public class Finanza
    {
        public int Id { get; set; }

        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public TipoMovimiento Tipo { get; set; }
        public decimal Monto { get; set; }
        public string? Descripcion { get; set; }

        // Cada movimiento usa una categoria del mismo tipo (Gasto o Ingreso).
        public int CategoriaFinanzaId { get; set; }
        public CategoriaFinanza? CategoriaFinanza { get; set; }
    }
}
