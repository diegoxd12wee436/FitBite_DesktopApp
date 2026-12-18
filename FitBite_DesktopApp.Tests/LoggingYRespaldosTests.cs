using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Infrastructure.Logging;
using FitBite_DesktopApp.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FitBite_DesktopApp.Tests
{
    public class LoggingYRespaldosTests
    {
        [Fact]
        public void LoggerDeArchivo_EscribeMensajesYNiveles()
        {
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_logs_{Guid.NewGuid():N}");
            try
            {
                using (var provider = new ArchivoLoggerProvider(carpeta))
                using (var factory = LoggerFactory.Create(b => b
                    .AddProvider(provider)
                    .SetMinimumLevel(LogLevel.Trace)))
                {
                    var logger = factory.CreateLogger("Prueba.Log");
                    logger.LogInformation("Hola {Nombre}", "Diego");
                    logger.LogWarning("Cuidado");
                    logger.LogError(new InvalidOperationException("boom"), "Fallo algo");
                }

                string ruta = Path.Combine(carpeta, $"fitbite_{DateTime.Now:yyyy-MM-dd}.log");
                Assert.True(File.Exists(ruta));
                string contenido = File.ReadAllText(ruta);

                Assert.Contains("[INF] Prueba.Log: Hola Diego", contenido);
                Assert.Contains("[WRN] Prueba.Log: Cuidado", contenido);
                Assert.Contains("[ERR] Prueba.Log: Fallo algo", contenido);
                Assert.Contains("InvalidOperationException", contenido);
                Assert.Contains("boom", contenido);
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        [Fact]
        public async Task Respaldo_SiYaExisteElDeHoy_NoCreaOtro()
        {
            using var db = new TestDatabase();
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_resp_{Guid.NewGuid():N}");
            try
            {
                await ConfigurarCarpetaAsync(db, carpeta);
                var service = CrearServicio(db);

                string? primero = await service.RespaldarSiCorrespondeAsync();
                Assert.NotNull(primero);
                Assert.True(File.Exists(primero));

                string? segundo = await service.RespaldarSiCorrespondeAsync();
                Assert.Null(segundo);
                Assert.Single(Directory.GetFiles(carpeta, "fitbite_*.db"));
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        [Fact]
        public async Task RespaldoManual_CopiaLosDatosYSePuedeAbrir()
        {
            using var db = new TestDatabase();
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_resp_{Guid.NewGuid():N}");
            try
            {
                await ConfigurarCarpetaAsync(db, carpeta);
                var categoria = await db.CrearCategoriaAsync("Pudines");
                await db.CrearProductoAsync(categoria.Id, "Pudin de elote", precio: 30m, stock: 5m);
                var service = CrearServicio(db);

                string ruta1 = await service.CrearRespaldoAsync();
                string ruta2 = await service.CrearRespaldoAsync();
                Assert.NotEqual(ruta1, ruta2);
                Assert.True(File.Exists(ruta1));
                Assert.True(File.Exists(ruta2));

                // El respaldo es una base SQLite valida con los datos copiados.
                await using var conn = new SqliteConnection($"Data Source={ruta1};Mode=ReadOnly;Pooling=False");
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Nombre FROM Productos";
                Assert.Equal("Pudin de elote", await cmd.ExecuteScalarAsync());
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        [Fact]
        public async Task Respaldo_ConservaSoloLosUltimos30()
        {
            using var db = new TestDatabase();
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_resp_{Guid.NewGuid():N}");
            try
            {
                await ConfigurarCarpetaAsync(db, carpeta);
                Directory.CreateDirectory(carpeta);

                // 32 respaldos viejos simulados; los dos mas antiguos deben desaparecer.
                for (int i = 1; i <= 32; i++)
                {
                    string nombre = $"fitbite_202601{i:00}_000000_000.db";
                    await File.WriteAllTextAsync(Path.Combine(carpeta, nombre), "viejo");
                }

                var service = CrearServicio(db);
                string nuevo = await service.CrearRespaldoAsync();

                var restantes = Directory.GetFiles(carpeta, "fitbite_*.db");
                Assert.Equal(RespaldoService.MaxRespaldos, restantes.Length);
                Assert.Contains(nuevo, restantes);
                Assert.False(File.Exists(Path.Combine(carpeta, "fitbite_20260101_000000_000.db")));
                Assert.False(File.Exists(Path.Combine(carpeta, "fitbite_20260102_000000_000.db")));
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        [Fact]
        public async Task RespaldoSinBaseDatos_LanzaRegla()
        {
            string rutaInexistente = Path.Combine(Path.GetTempPath(), $"no_existe_{Guid.NewGuid():N}.db");
            var almacen = new AlmacenRespaldosSqlite(rutaInexistente);
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_resp_{Guid.NewGuid():N}");
            try
            {
                using var db = new TestDatabase();
                await ConfigurarCarpetaAsync(db, carpeta);
                var service = new RespaldoService(db.UowFactory, almacen, NullLogger<RespaldoService>.Instance);

                await Assert.ThrowsAsync<ReglaNegocioException>(() => service.CrearRespaldoAsync());
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        private static RespaldoService CrearServicio(TestDatabase db)
        {
            var almacen = new AlmacenRespaldosSqlite(db.Ruta);
            return new RespaldoService(db.UowFactory, almacen, NullLogger<RespaldoService>.Instance);
        }

        private static async Task ConfigurarCarpetaAsync(TestDatabase db, string carpeta)
        {
            var configuracion = new ConfiguracionNegocioService(db.UowFactory);
            var config = await configuracion.ObtenerAsync();
            config.RutaRespaldo = carpeta;
            await configuracion.GuardarAsync(config);
        }
    }
}
