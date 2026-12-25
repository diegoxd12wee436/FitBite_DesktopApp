namespace FitBite_DesktopApp.Application.Models
{
    // Formas de calcular el nuevo precio en una actualizacion masiva por region.
    public enum ModoActualizacionPrecios
    {
        // Precio = costo + porcentaje del costo (por ejemplo costo + 50 %).
        MargenSobreCosto,

        // Precio = precio actual ajustado en el porcentaje indicado (puede ser negativo).
        AjustePorcentual
    }

    // Resultado del calculo para un producto antes de aplicar la actualizacion masiva.
    public sealed class PropuestaPrecioProducto
    {
        public int ProductoId { get; init; }
        public string Nombre { get; init; } = string.Empty;
        public decimal Costo { get; init; }
        public decimal PrecioActual { get; init; }
        public decimal PrecioNuevo { get; init; }
        public bool Cambia => PrecioNuevo != PrecioActual;
    }
}
