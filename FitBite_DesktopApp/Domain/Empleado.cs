namespace FitBite_DesktopApp.Domain
{
    // Persona que trabaja en el negocio. No se borra: solo se desactiva.
    public class Empleado
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Puesto { get; set; }
        public string? Telefono { get; set; }
        public bool Activo { get; set; } = true;
    }
}
