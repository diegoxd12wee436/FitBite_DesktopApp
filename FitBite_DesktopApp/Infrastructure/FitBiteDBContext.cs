using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace FitBite_DesktopApp.Infrastructure
{
    public class FitBiteDBContext : DbContext
    {
        // Ruta de la base de datos: %LocalAppData%\Fitbite\fitbite.db
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string dir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appPath = Path.Combine(dir, "Fitbite");
            Directory.CreateDirectory(appPath);
            string dbPath = Path.Combine(appPath, "fitbite.db");

            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }

        // Por ahora las cantidades y el dinero se guardan como double (se corrige en la Fase 2).
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
        }

        // Tablas de la base de datos
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<DetalleVenta> DetallesVentas { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<Finanza> Finanzas { get; set; }
    }
}
