namespace FitBite_DesktopApp.Application.Models
{
    // Configuracion del bot de Telegram. Vive fuera del repositorio
    // (%LocalAppData%\Fitbite\telegram.json) para no subir el token a git.
    public class ConfiguracionTelegram
    {
        public bool Activo { get; set; } = true;
        public string Token { get; set; } = string.Empty;
        public List<long> ChatsPermitidos { get; set; } = new();
    }
}
