using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitBite_DesktopApp.Infrastructure
{
    public static class DependencyInjection
    {
        // Registra la base de datos y el UnitOfWork. Se puede pasar otra ruta (util en pruebas).
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? rutaBaseDatos = null)
        {
            string ruta = rutaBaseDatos ?? RutaBaseDatos.RutaPorDefecto();

            services.AddDbContextFactory<FitBiteDBContext>(options =>
                options.UseSqlite(RutaBaseDatos.CadenaConexion(ruta)));

            services.AddTransient<IUnitOfWorkFactory, UnitOfWorkFactory>();
            return services;
        }

        // Aplica las migraciones pendientes. Se llama una vez al arrancar la app.
        public static async Task MigrarBaseDatosAsync(this IServiceProvider services, CancellationToken ct = default)
        {
            var factory = services.GetRequiredService<IDbContextFactory<FitBiteDBContext>>();
            await using var db = await factory.CreateDbContextAsync(ct);
            await db.Database.MigrateAsync(ct);
        }
    }
}
