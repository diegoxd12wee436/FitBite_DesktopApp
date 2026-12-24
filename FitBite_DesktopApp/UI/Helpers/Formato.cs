using System.Globalization;
using System.Text;

namespace FitBite_DesktopApp.UI.Helpers
{
    // Formatos de la interfaz: moneda con el simbolo del negocio, fechas cortas y numeros.
    public static class Formato
    {
        public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-NI");

        private static readonly string[] Meses = { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic" };
        private static readonly string[] MesesLargos = { "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };

        public static string Moneda(decimal monto, string simbolo)
        {
            string numero = monto == decimal.Truncate(monto)
                ? monto.ToString("N0", Cultura)
                : monto.ToString("N2", Cultura);
            return $"{simbolo}{numero}";
        }

        public static string Cantidad(decimal cantidad) => cantidad.ToString("0.##", Cultura);

        // Igual que Moneda, pero los negativos salen como "-C$120" y no "C$-120".
        public static string MonedaConSigno(decimal monto, string simbolo)
        {
            return monto < 0 ? $"-{Moneda(-monto, simbolo)}" : Moneda(monto, simbolo);
        }

        // Formato unico de la interfaz: "23 dic 2026".
        public static string FechaCorta(DateTime fecha) =>
            $"{fecha.Day} {Meses[fecha.Month - 1]} {fecha.Year}";

        public static string FechaCorta(DateOnly fecha) =>
            $"{fecha.Day} {Meses[fecha.Month - 1]} {fecha.Year}";

        // Se conserva el nombre para los textos existentes; usa el mismo formato legible.
        public static string FechaMedia(DateOnly fecha) => FechaCorta(fecha);

        public static string FechaHora(DateTime fecha) =>
            $"{FechaCorta(fecha)} · {fecha:HH:mm}";

        // Rango semanal: "21 al 27 dic 2026" o "28 dic 2026 al 3 ene 2027".
        public static string RangoSemanal(DateOnly desde, DateOnly hasta)
        {
            if (desde.Year == hasta.Year && desde.Month == hasta.Month)
                return $"{desde.Day} al {hasta.Day} {Meses[hasta.Month - 1]} {hasta.Year}";
            return $"{FechaCorta(desde)} al {FechaCorta(hasta)}";
        }

        // Titulo mensual: "Diciembre de 2026".
        public static string RangoMensual(DateOnly fecha) =>
            $"{MesesLargos[fecha.Month - 1]} de {fecha.Year}";

        // Titulo anual: "2026".
        public static string RangoAnual(DateOnly fecha) => fecha.Year.ToString(CultureInfo.InvariantCulture);

        // Deja solo digitos, "/" y "-" para los campos de fecha (dd/mm/aaaa).
        public static string LimpiarFecha(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            var sb = new StringBuilder(10);
            foreach (char c in texto)
            {
                if (char.IsDigit(c) || c == '/' || c == '-')
                    sb.Append(c);
                if (sb.Length >= 10)
                    break;
            }
            return sb.ToString();
        }

        // Acepta dd/MM/yyyy, d/M/yyyy, dd-MM-yyyy y formatos equivalentes.
        public static bool TryParsearFecha(string? texto, out DateOnly fecha)
        {
            fecha = default;
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            string limpio = texto.Trim();
            string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yy", "d/M/yy" };
            if (DateTime.TryParseExact(limpio, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime valor)
                || DateTime.TryParse(limpio, Cultura, DateTimeStyles.None, out valor))
            {
                fecha = DateOnly.FromDateTime(valor);
                return true;
            }
            return false;
        }

        // Deja solo digitos y un separador decimal; acepta coma o punto.
        public static string LimpiarNumero(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            var sb = new StringBuilder(texto.Length);
            bool hayPunto = false;

            foreach (char c in texto.Trim())
            {
                if (char.IsDigit(c))
                {
                    sb.Append(c);
                }
                else if ((c == '.' || c == ',') && !hayPunto)
                {
                    hayPunto = true;
                    sb.Append('.');
                }
            }

            string limpio = sb.ToString();
            if (limpio.StartsWith('.'))
                limpio = "0" + limpio;

            int punto = limpio.IndexOf('.');
            if (punto >= 0 && limpio.Length - punto - 1 > 2)
                limpio = limpio[..(punto + 3)];

            // Quita ceros a la izquierda que no aportan (deja "0." mientras se escribe un decimal).
            int inicio = 0;
            while (inicio < limpio.Length - 1 && limpio[inicio] == '0' && limpio[inicio + 1] != '.')
                inicio++;

            if (inicio > 0)
                limpio = limpio[inicio..];

            if (limpio.Length > 12)
                limpio = limpio[..12];

            return limpio;
        }

        public static decimal? ParsearMonto(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return null;

            return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal monto)
                ? monto
                : null;
        }

        // Minusculas y sin tildes para buscar "cafe" y encontrar "Café".
        public static string NormalizarBusqueda(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string descompuesto = texto.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (char c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
    }
}
