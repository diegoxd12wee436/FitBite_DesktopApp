namespace FitBite_DesktopApp.Application.Exceptions
{
    // Se busca algo (producto, venta, categoria...) que no existe en la base de datos.
    public class NoEncontradoException : ReglaNegocioException
    {
        public NoEncontradoException(string mensaje) : base(mensaje) { }
    }
}
