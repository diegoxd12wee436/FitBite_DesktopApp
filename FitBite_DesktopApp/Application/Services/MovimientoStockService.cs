using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;

namespace FitBite_DesktopApp.Application.Services
{
    public class MovimientoStockService
    {
        // Agrega el movimiento al contexto SIN guardar: lo guarda el servicio que lo llama
        // para que stock + movimiento queden en una sola transaccion.
        public static void RegistrarMovimientoStock(FitBiteDBContext db, string motivoMensaje, decimal cantidad, int productoId, TipoMovimientoInventario type)
        {
            var movimientoStock = new MovimientoInventario()
            {
                Tipo = type,
                Cantidad = cantidad,
                Motivo = motivoMensaje,
                ProductoId = productoId
            };

            db.MovimientosInventario.Add(movimientoStock);
        }
    }
}
