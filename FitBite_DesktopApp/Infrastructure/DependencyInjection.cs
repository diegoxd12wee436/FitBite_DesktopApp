using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Infrastructure.Logging;
using FitBite_DesktopApp.Infrastructure.Persistence;
using FitBite_DesktopApp.Infrastructure.Respaldos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FitBite_DesktopApp.Infrastructure
{
    public static class DependencyInjection
    {
        // Registra la base de datos, el UnitOfWork, respaldos y el respaldo automatico.
        // Se puede pasar otra ruta (util en pruebas).
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? rutaBaseDatos = null)
        {
            string ruta = rutaBaseDatos ?? RutaBaseDatos.RutaPorDefecto();

            services.AddDbContextFactory<FitBiteDBContext>(options =>
                options.UseSqlite(RutaBaseDatos.CadenaConexion(ruta)));

            services.AddTransient<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.AddSingleton<IAlmacenRespaldos>(new AlmacenRespaldosSqlite(ruta));
            services.AddHostedService<RespaldoAutomaticoHostedService>();
            return services;
        }

        // Logging a archivo de texto (un archivo por dia en %LocalAppData%\Fitbite\logs).
        public static IServiceCollection AddArchivoLogging(this IServiceCollection services, string? carpetaLogs = null)
        {
            string carpeta = carpetaLogs ?? RutaLogs.CarpetaPorDefecto();
            services.AddLogging(builder => builder.AddProvider(new ArchivoLoggerProvider(carpeta)));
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
