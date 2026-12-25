namespace FitBite_DesktopApp.Domain
{
    // Registro de asistencia de un empleado en un dia (una sola asistencia por dia).
    public class AsistenciaEmpleado
    {
        public int Id { get; set; }

        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }

        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public TimeOnly? HoraEntrada { get; set; }
        public TimeOnly? HoraSalida { get; set; }
        public string? Notas { get; set; }
    }
}
