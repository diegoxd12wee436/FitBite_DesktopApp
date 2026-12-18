namespace FitBite_DesktopApp.Application.Services
{
    // Un item del carrito antes de cobrar: producto + cantidad elegida.
    public class Carrito
    {
        public int IdProducto { get; set; }
        public decimal Cantidad { get; set; }
    }
}
