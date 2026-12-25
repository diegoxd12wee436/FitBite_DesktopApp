using System.IO;
using System.Windows.Media.Imaging;

namespace FitBite_DesktopApp.UI.Helpers
{
    public static class Imagenes
    {
        private static readonly string[] ExtensionesFoto = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

        public static string CarpetaFotos => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Fitbite", "fotos");

        // Guarda una copia de la foto elegida en la carpeta de la app.
        // Asi el producto no depende de que el archivo original siga en su lugar.
        public static string CopiarFotoProducto(string rutaOrigen)
        {
            if (string.IsNullOrWhiteSpace(rutaOrigen) || !File.Exists(rutaOrigen))
                throw new FileNotFoundException("No se encontro la foto elegida.", rutaOrigen);

            string carpeta = CarpetaFotos;
            Directory.CreateDirectory(carpeta);

            string extension = Path.GetExtension(rutaOrigen).ToLowerInvariant();
            if (!ExtensionesFoto.Contains(extension))
                extension = ".jpg";

            string destino = Path.Combine(carpeta, $"producto_{Guid.NewGuid():N}{extension}");
            File.Copy(rutaOrigen, destino, overwrite: false);
            return destino;
        }

        // Borra una foto solo si vive en la carpeta propia de la app (nunca archivos del usuario).
        public static void EliminarFotoPropia(string? ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                return;

            try
            {
                string completa = Path.GetFullPath(ruta);
                string prefijo = Path.GetFullPath(CarpetaFotos) + Path.DirectorySeparatorChar;
                if (completa.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase) && File.Exists(completa))
                    File.Delete(completa);
            }
            catch
            {
                // Si no se puede borrar, no afecta al guardado del producto.
            }
        }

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
