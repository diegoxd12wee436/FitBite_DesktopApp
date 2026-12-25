using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Una venta del dia para la ventana "Ventas de hoy".
    public sealed class VentaDiaViewModel
    {
        public VentaDiaViewModel(Venta venta, Func<decimal, string> formatear)
        {
            Id = venta.Id;
            HoraTexto = venta.FechaHora.ToString("HH:mm");
            MetodoNombre = venta.MetodoPago?.Nombre ?? "Sin método";
            LocalizacionNombre = string.IsNullOrWhiteSpace(venta.Localizacion?.Nombre)
                ? string.Empty
                : venta.Localizacion!.Nombre.Trim();
            decimal unidades = venta.Detalles.Sum(d => d.Cantidad);
            ArticulosTexto = $"{Formato.Cantidad(unidades)} art.";
            UbicacionTexto = LocalizacionNombre.Length > 0
                ? $"{ArticulosTexto} · {LocalizacionNombre}"
                : ArticulosTexto;
            Total = venta.Total;
            TotalTexto = formatear(venta.Total);
        }

        public int Id { get; }
        public string NumeroTexto => $"#{Id}";
        public string HoraTexto { get; }
        public string MetodoNombre { get; }
        public string LocalizacionNombre { get; }
        public string ArticulosTexto { get; }
        public string UbicacionTexto { get; }
        public decimal Total { get; }
        public string TotalTexto { get; }
        public string NombreAnularAccesible => $"Anular venta {NumeroTexto}";
    }
}
