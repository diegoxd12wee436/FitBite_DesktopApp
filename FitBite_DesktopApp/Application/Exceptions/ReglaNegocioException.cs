namespace FitBite_DesktopApp.Application.Exceptions
{
    // Error de una regla del negocio (ej: stock insuficiente, monto invalido).
    // La UI atrapa esta excepcion y muestra su Message al usuario sin cerrar la app.
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje) { }
    }
}
