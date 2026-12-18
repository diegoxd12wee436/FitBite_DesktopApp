namespace FitBite_DesktopApp.Application.Exceptions
{
    // Telegram respondio con error (token invalido, otro bot usando getUpdates, etc.).
    public class TelegramApiException : Exception
    {
        public TelegramApiException(string message) : base(message)
        {
        }
    }
}
