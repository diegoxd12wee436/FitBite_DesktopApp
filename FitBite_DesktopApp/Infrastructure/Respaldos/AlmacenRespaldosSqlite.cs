using FitBite_DesktopApp.Application.Abstractions;
using Microsoft.Data.Sqlite;
using System.IO;

namespace FitBite_DesktopApp.Infrastructure.Respaldos
{
    // Copia la base SQLite usando la API de respaldo en linea de SQLite:
    // asi el archivo queda consistente aunque la app este escribiendo en ese momento.
    public class AlmacenRespaldosSqlite : IAlmacenRespaldos
    {
        private readonly string _rutaBaseDatos;
        private readonly string _cadenaConexion;

        public AlmacenRespaldosSqlite(string rutaBaseDatos)
        {
            _rutaBaseDatos = rutaBaseDatos;
            _cadenaConexion = RutaBaseDatos.CadenaConexion(rutaBaseDatos);
        }

        public string CarpetaRespaldosPorDefecto =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fitbite",
                "respaldos");

        public bool BaseDatosExiste => File.Exists(_rutaBaseDatos);

        public async Task<string> CrearCopiaAsync(string carpetaDestino, string nombreArchivo, CancellationToken ct = default)
        {
            Directory.CreateDirectory(carpetaDestino);
            string rutaDestino = Path.Combine(carpetaDestino, nombreArchivo);

            // Pooling=False para poder liberar el archivo destino de inmediato.
            var cadenaDestino = new SqliteConnectionStringBuilder
            {
                DataSource = rutaDestino,
                Pooling = false
            }.ToString();

            bool copiaTerminada = false;
            try
            {
                await using var origen = new SqliteConnection(_cadenaConexion);
                await origen.OpenAsync(ct);

                await using var destino = new SqliteConnection(cadenaDestino);
                await destino.OpenAsync(ct);

                origen.BackupDatabase(destino);
                copiaTerminada = true;
                return rutaDestino;
            }
            finally
            {
                // Si fallo a medias, no dejamos un archivo danado haciendose pasar por respaldo.
                if (!copiaTerminada && File.Exists(rutaDestino))
                {
                    try { File.Delete(rutaDestino); } catch { /* se ignora */ }
                }
            }
        }

        public Task<List<string>> ListarRespaldosAsync(string carpeta, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (!Directory.Exists(carpeta))
                return Task.FromResult(new List<string>());

            var archivos = Directory
                .GetFiles(carpeta, "fitbite_*.db")
                .OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Task.FromResult(archivos);
        }

        public Task EliminarAsync(string rutaArchivo, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (File.Exists(rutaArchivo))
                File.Delete(rutaArchivo);

            return Task.CompletedTask;
        }
    }
}
