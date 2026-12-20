using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.IO;

namespace FitBite_DesktopApp.Infrastructure
{
    // Un solo lugar decide donde vive la base de datos SQLite.
    public static class RutaBaseDatos
    {
        public static string RutaPorDefecto()
        {
            // Permite abrir la app contra otra base (util para pruebas o demos)
            // sin tocar la base real del negocio.
            string? rutaPrueba = Environment.GetEnvironmentVariable("FITBITE_DB_PATH");
            if (!string.IsNullOrWhiteSpace(rutaPrueba))
            {
                string rutaCompleta = Path.GetFullPath(rutaPrueba);
                string? carpetaPrueba = Path.GetDirectoryName(rutaCompleta);
                if (!string.IsNullOrEmpty(carpetaPrueba))
                    Directory.CreateDirectory(carpetaPrueba);
                return rutaCompleta;
            }

            string carpeta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fitbite");

            Directory.CreateDirectory(carpeta);
            return Path.Combine(carpeta, "fitbite.db");
        }

        public static string CadenaConexion(string rutaArchivo) => $"Data Source={rutaArchivo}";
    }

    // Lo usa "dotnet ef migrations add" para crear la base sin levantar la ventana WPF.
    public class FitBiteDBContextFactory : IDesignTimeDbContextFactory<FitBiteDBContext>
    {
        public FitBiteDBContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<FitBiteDBContext>()
                .UseSqlite(RutaBaseDatos.CadenaConexion(RutaBaseDatos.RutaPorDefecto()))
                .Options;

            return new FitBiteDBContext(options);
        }
    }
}
