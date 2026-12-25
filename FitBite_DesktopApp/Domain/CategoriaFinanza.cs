namespace FitBite_DesktopApp.Domain
{
    // Categoria de gasto o de ingreso extra. Editable por el negocio.
    // El Tipo dice si la categoria sirve para gastos o para ingresos.
    public class CategoriaFinanza
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public TipoMovimiento Tipo { get; set; }
        public bool Activo { get; set; } = true;
    }
}
