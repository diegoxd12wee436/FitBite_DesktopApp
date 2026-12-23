using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un movimiento del historial de inventario: entrada o salida con su motivo.
    public sealed class InventarioMovimientoItemViewModel
    {
        public InventarioMovimientoItemViewModel(MovimientoInventario movimiento)
        {
            Id = movimiento.Id;
            ProductoId = movimiento.ProductoId;
            ProductoNombre = string.IsNullOrWhiteSpace(movimiento.Producto?.Nombre)
                ? "Producto"
                : movimiento.Producto!.Nombre!.Trim();
            string? unidad = string.IsNullOrWhiteSpace(movimiento.Producto?.UnidadMedida)
                ? null
                : movimiento.Producto!.UnidadMedida!.Trim();
            Tipo = movimiento.Tipo;
            EsEntrada = movimiento.Tipo == TipoMovimientoInventario.Entrada;
            EsSalida = !EsEntrada;
            string cantidad = Formato.Cantidad(movimiento.Cantidad);
            CantidadTexto = (EsEntrada ? "+" : "-") + (unidad is null ? cantidad : $"{cantidad} {unidad}");
            Motivo = string.IsNullOrWhiteSpace(movimiento.Motivo)
                ? (EsEntrada ? "Entrada de inventario" : "Salida de inventario")
                : movimiento.Motivo.Trim();
            FechaTexto = Formato.FechaCorta(movimiento.Fecha);
        }

        public int Id { get; }
        public int ProductoId { get; }
        public string ProductoNombre { get; }
        public TipoMovimientoInventario Tipo { get; }
        public bool EsEntrada { get; }
        public bool EsSalida { get; }
        public string CantidadTexto { get; }
        public string Motivo { get; }
        public string FechaTexto { get; }
    }
}
