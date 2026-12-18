namespace FitBite_DesktopApp.Domain
{
    // Direccion del dinero: entra (Ingreso) o sale (Gasto).
    public enum TipoMovimiento
    {
        Gasto,
        Ingreso
    }

    // Categorias fijas de momento; en la siguiente fase pasan a ser una tabla editable.
    public enum CategoriaGasto
    {
        Alquiler,
        Servicios,
        SalarioTrabajadores,
        Mantenimiento,
        Insumos,
        Otros
    }

    public class Finanza
    {
        public int Id { get; set; }

        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public TipoMovimiento Tipo { get; set; }
        public decimal Monto { get; set; }
        public string? Descripcion { get; set; }
        public CategoriaGasto? CategoriaGasto { get; set; } = null; // solo si es gasto
    }
}
