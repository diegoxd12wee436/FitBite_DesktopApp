namespace FitBite_DesktopApp.Domain
{
    // Localizacion (region o local) donde el negocio vende, por ejemplo Jinotepe o Managua.
    // El stock es compartido; cada localizacion tiene su propio costo y precio por producto.
    public class Localizacion
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool Activa { get; set; } = true;

        // Localizacion principal: la que se usa por defecto al vender y al crear productos.
        public bool EsBase { get; set; }

        public List<ProductoLocalizacion> PreciosProductos { get; set; } = new();
    }
}
