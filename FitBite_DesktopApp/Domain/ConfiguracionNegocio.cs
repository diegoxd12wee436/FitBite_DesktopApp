namespace FitBite_DesktopApp.Domain
{
    // Datos del negocio que el usuario puede cambiar desde Ajustes.
    // Es una sola fila (Id = 1).
    public class ConfiguracionNegocio
    {
        public int Id { get; set; } = 1;
        public string NombreNegocio { get; set; } = "Mi negocio";
        public string Moneda { get; set; } = "$";

        // Ruta o nombre del archivo del logo (opcional).
        public string? Logo { get; set; }

        // Carpeta donde se guardan los respaldos de la base (opcional).
        public string? RutaRespaldo { get; set; }
    }
}
