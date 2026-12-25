using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un producto en la lista de Inventario: stock actual, minimo y estado.
    public sealed class InventarioStockItemViewModel
    {
        public InventarioStockItemViewModel(Producto producto)
        {
            Id = producto.Id;
            Nombre = string.IsNullOrWhiteSpace(producto.Nombre) ? "Sin nombre" : producto.Nombre.Trim();
            CategoriaNombre = string.IsNullOrWhiteSpace(producto.Categoria?.Nombre)
                ? "Sin categoría"
                : producto.Categoria!.Nombre.Trim();
            string? unidad = string.IsNullOrWhiteSpace(producto.UnidadMedida) ? null : producto.UnidadMedida.Trim();
            // "Unidad" es el valor por defecto: no aporta nada repetirlo en cada fila.
            bool unidadAporta = unidad is not null
                && !unidad.Equals("Unidad", StringComparison.OrdinalIgnoreCase)
                && !unidad.Equals("Unidades", StringComparison.OrdinalIgnoreCase);
            UnidadMedida = unidadAporta ? unidad : null;
            StockActual = producto.StockActual;
            StockMinimo = producto.StockMinimo;
            Activo = producto.Activo;

            EsAgotado = StockActual <= 0;
            EsStockBajo = StockActual > 0 && StockActual <= StockMinimo;
            EsDisponible = !EsAgotado && !EsStockBajo;

            StockTexto = StockActual == decimal.Truncate(StockActual)
                ? StockActual.ToString("0", Formato.Cultura)
                : Formato.Cantidad(StockActual);
            MinimoTexto = StockMinimo > 0
                ? CantidadConUnidad(StockMinimo)
                : "Sin mínimo";
            DetalleTexto = $"{CategoriaNombre} · {MinimoTexto}";
            EstadoTexto = EsAgotado ? "Agotado" : EsStockBajo ? "Stock bajo" : "Disponible";
        }

        public int Id { get; }
        public string Nombre { get; }
        public string CategoriaNombre { get; }
        public string? UnidadMedida { get; }
        public decimal StockActual { get; }
        public decimal StockMinimo { get; }
        public bool Activo { get; }
        public bool EsAgotado { get; }
        public bool EsStockBajo { get; }
        public bool EsDisponible { get; }
        public string StockTexto { get; }
        public string UnidadTexto => UnidadMedida is null ? string.Empty : $"Se mide en {UnidadMedida}";
        public bool TieneUnidad => UnidadMedida != null;
        public string MinimoTexto { get; }
        public string DetalleTexto { get; }
        public string EstadoTexto { get; }

        public string NombreAccionAccesible => $"Registrar movimiento de {Nombre}";

        public string CantidadConUnidad(decimal cantidad)
        {
            string numero = Formato.Cantidad(cantidad);
            return UnidadMedida is null ? numero : $"{numero} {UnidadMedida}";
        }
    }
}
