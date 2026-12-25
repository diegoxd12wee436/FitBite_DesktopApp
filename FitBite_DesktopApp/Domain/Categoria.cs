namespace FitBite_DesktopApp.Domain
{
    // Categoria de producto editable. Sirve para cualquier negocio (pudines, ropa, etc.).
    public class Categoria
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;

        public List<Producto> Productos { get; set; } = new List<Producto>();
    }
}
