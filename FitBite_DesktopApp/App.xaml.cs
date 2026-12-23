using FitBite_DesktopApp.Application;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows;

namespace FitBite_DesktopApp
{
    public partial class App : System.Windows.Application
    {
        // El Host nos da inyeccion de dependencias (servicios, base de datos)
        // y mas adelante servira para correr el bot en segundo plano.
        private readonly IHost _host;

        public App()
        {
            _host = Host.CreateDefaultBuilder()
                .ConfigureServices((_, services) =>
                {
                    services.AddApplication();
                    services.AddInfrastructure();
                    services.AddArchivoLogging();
                    services.AddSingleton<UI.ViewModels.PosViewModel>();
                    services.AddSingleton<UI.ViewModels.EncargosViewModel>();
                    services.AddSingleton<UI.ViewModels.ProductosViewModel>();
                    services.AddSingleton<UI.ViewModels.InventarioViewModel>();
                    services.AddSingleton<UI.ViewModels.FinanzasViewModel>();
                    services.AddSingleton<UI.ViewModels.EmpleadosViewModel>();
                    services.AddSingleton<UI.ViewModels.AjustesViewModel>();
                    services.AddSingleton<UI.ViewModels.AyudaViewModel>(sp => new UI.ViewModels.AyudaViewModel(
                        sp.GetRequiredService<Application.Services.ConfiguracionNegocioService>(),
                        sp.GetRequiredService<Application.Abstractions.IAlmacenRespaldos>(),
                        sp.GetRequiredService<Application.Abstractions.IConfiguracionTelegramStore>(),
                        RutaBaseDatos.RutaPorDefecto()));
                    services.AddSingleton<UI.ViewModels.ShellViewModel>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var logger = _host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("FitBite_DesktopApp.App");
            DispatcherUnhandledException += (_, args) =>
            {
                logger.LogError(args.Exception, "Excepcion no controlada en la interfaz");
            };

            try
            {
                // Primero dejamos la base lista y despues arrancamos los servicios en segundo plano
                // (el respaldo automatico necesita las tablas ya migradas).
                await _host.Services.MigrarBaseDatosAsync();
                await _host.StartAsync();
                logger.LogInformation("FitBite inicio correctamente. Base de datos en {Ruta}", RutaBaseDatos.RutaPorDefecto());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "No se pudo iniciar FitBite");
                MessageBox.Show(
                    $"No se pudo iniciar la base de datos:\n{ex.Message}",
                    "FitBite",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(-1);
                return;
            }

            var ventana = _host.Services.GetRequiredService<MainWindow>();
            ventana.Show();
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            try
            {
                await _host.StopAsync();
            }
            finally
            {
                _host.Dispose();
            }
            base.OnExit(e);
        }
    }
}
