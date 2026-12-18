namespace FitBite_DesktopApp.Application.Models
{
    // Mensaje recibido de Telegram ya simplificado (solo lo que usa el bot).
    public class ActualizacionTelegram
    {
        public long UpdateId { get; set; }
        public long ChatId { get; set; }
        public string? Texto { get; set; }
        public string? NombreUsuario { get; set; }
    }
}
