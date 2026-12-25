namespace FitBite_DesktopApp.UI.ViewModels
{
    // Opcion del desplegable de categorias en el formulario de producto.
    public sealed class CategoriaOpcionViewModel
    {
        public CategoriaOpcionViewModel(int id, string nombre)
        {
            Id = id;
            Nombre = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }

        // Nombre legible para accesibilidad (lectores de pantalla) y depuracion.
        public override string ToString() => Nombre;
    }
}
