namespace FitBite_DesktopApp.Domain
{
    // Metodo con el que el cliente paga (Efectivo, Tarjeta, Transferencia...).
    // Es una tabla editable: cada negocio agrega o quita los que use.
    public class MetodoPago
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;

        // El metodo que la UI preselecciona al cobrar (en este negocio: Efectivo).
        public bool EsPredeterminado { get; set; }
    }
}
