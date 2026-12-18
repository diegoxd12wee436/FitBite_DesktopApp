namespace FitBite_DesktopApp.Application.Abstractions
{
    // Operaciones de archivo necesarias para respaldar la base de datos.
    // Application decide cuando y con que nombre; Infrastructure sabe como copiarla.
    public interface IAlmacenRespaldos
    {
        string CarpetaRespaldosPorDefecto { get; }
        bool BaseDatosExiste { get; }

        Task<string> CrearCopiaAsync(string carpetaDestino, string nombreArchivo, CancellationToken ct = default);
        Task<List<string>> ListarRespaldosAsync(string carpeta, CancellationToken ct = default);
        Task EliminarAsync(string rutaArchivo, CancellationToken ct = default);
    }
}
