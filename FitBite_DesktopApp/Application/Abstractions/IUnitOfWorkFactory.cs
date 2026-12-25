namespace FitBite_DesktopApp.Application.Abstractions
{
    // Crea un IUnitOfWork nuevo (con su propio DbContext) por cada operacion.
    // Asi una operacion no ve datos viejos en cache de otra, y cada SaveChanges es una transaccion.
    public interface IUnitOfWorkFactory
    {
        IUnitOfWork Create();
    }
}
