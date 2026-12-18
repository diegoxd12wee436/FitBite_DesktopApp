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
