using FitBite_DesktopApp.Application;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
                    services.AddSingleton<MainWindow>();
                })
                .Build();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                await _host.StartAsync();

                // Crea la base si no existe o aplica las migraciones nuevas antes de abrir la ventana.
                await _host.Services.MigrarBaseDatosAsync();
            }
            catch (Exception ex)
            {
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
            await _host.StopAsync();
            _host.Dispose();
            base.OnExit(e);
        }
    }
}
