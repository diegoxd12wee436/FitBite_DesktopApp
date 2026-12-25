namespace FitBite_DesktopApp.Application.Exceptions
{
    // Se intenta vender, anular o sacar mas stock del que hay disponible.
    public class StockInsuficienteException : ReglaNegocioException
    {
        public StockInsuficienteException(string mensaje) : base(mensaje) { }
    }
}
