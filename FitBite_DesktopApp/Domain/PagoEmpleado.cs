namespace FitBite_DesktopApp.Domain
{
    // Pago hecho a un empleado. Al registrarlo se crea tambien el gasto en Finanzas
    // (categoria "Salarios") y aqui se guarda la referencia para que no se dupliquen.
    public class PagoEmpleado
    {
        public int Id { get; set; }

        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }

        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public decimal Monto { get; set; }
        public string? Descripcion { get; set; }

        public int FinanzaId { get; set; }
        public Finanza? Finanza { get; set; }
    }
}
