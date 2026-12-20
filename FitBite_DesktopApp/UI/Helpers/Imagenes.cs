using System.IO;
using System.Windows.Media.Imaging;

namespace FitBite_DesktopApp.UI.Helpers
{
    public static class Imagenes
    {
        // Carga la foto del producto sin dejar el archivo bloqueado.
        // Si falta o esta danada devuelve null y la interfaz muestra la inicial.
        public static BitmapImage? Cargar(string? ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                return null;

            try
            {
                string rutaFinal = ruta.Trim();
                if (!Path.IsPathRooted(rutaFinal))
                    rutaFinal = Path.Combine(AppContext.BaseDirectory, rutaFinal);

                if (!File.Exists(rutaFinal))
                    return null;

                var imagen = new BitmapImage();
                imagen.BeginInit();
                imagen.CacheOption = BitmapCacheOption.OnLoad;
                imagen.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                imagen.DecodePixelWidth = 160;
                imagen.UriSource = new Uri(rutaFinal, UriKind.Absolute);
                imagen.EndInit();
                imagen.Freeze();
                return imagen;
            }
            catch
            {
                return null;
            }
        }
    }
}
