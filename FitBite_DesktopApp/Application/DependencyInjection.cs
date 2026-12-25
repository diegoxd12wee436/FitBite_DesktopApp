using FitBite_DesktopApp.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FitBite_DesktopApp.Application
{
    public static class DependencyInjection
    {
        // Los servicios no guardan estado: cada metodo crea su propio UnitOfWork.
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddTransient<ProductoService>();
            services.AddTransient<LocalizacionService>();
            services.AddTransient<CategoriaService>();
            services.AddTransient<VentaService>();
            services.AddTransient<InventarioService>();
            services.AddTransient<FinanzaService>();
            services.AddTransient<RespaldoService>();
            services.AddTransient<EmpleadoService>();
            services.AddTransient<AsistenciaService>();
            services.AddTransient<PagoEmpleadoService>();
            services.AddTransient<EncargoService>();
            services.AddTransient<TelegramBotService>();
            services.AddTransient<CategoriaFinanzaService>();
            services.AddTransient<MetodoPagoService>();
            services.AddTransient<ConfiguracionNegocioService>();
            return services;
        }
    }
}
