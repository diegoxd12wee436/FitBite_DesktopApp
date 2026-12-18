using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Application.Services
{
    public class VentaService
    {
        // Anular venta: devuelve el stock y deja registro del movimiento.
        public void AnularVenta(int VentaId)
        {
            using (var db = new FitBiteDBContext())
            {
                var ventaAnular = db.Ventas.Include(v => v.Detalles).FirstOrDefault(v => v.Id == VentaId);

                if (ventaAnular == null)
                    throw new ArgumentException("NO SE ENCONTRO NINGUNA VENTA CON ESE ID");
                if (ventaAnular.Anulada == true)
                    throw new ArgumentException("La venta ya fue anulada");

                ventaAnular.Anulada = true;

                foreach (var detalle in ventaAnular.Detalles)
                {
                    // restablezco el stock
                    var producto = db.Productos.Find(detalle.ProductoId);
                    if (producto == null)
                        throw new ArgumentException("No se encontro el producto para restablecer el stock");

                    producto.StockActual += detalle.Cantidad;

                    MovimientoStockService.RegistrarMovimientoStock(db, $"Anulacion de venta de producto: {producto.Nombre}", detalle.Cantidad, producto.Id, TipoMovimientoInventario.Entrada);
                }
                db.SaveChanges();
            }
        }

        // Filtrar ventas por fecha
        public List<Venta> FiltrarVentasRead(DateOnly date, bool mostrarTodas)
        {
            using (var db = new FitBiteDBContext())
            {
                if (mostrarTodas == true)
                    return db.Ventas.Include(v => v.Detalles).Where(v => v.Fecha == date).ToList();

                return db.Ventas.Include(v => v.Detalles).Where(v => v.Fecha == date && v.Anulada == false).ToList();
            }
        }

        // Realizar venta
        public void VentaARealizar(List<Carrito> cars, Venta.MetodoPago metodoPago)
        {
            if (cars == null || cars.Count == 0) throw new ArgumentException("No se agrego ningun producto al carrito");

            decimal sum = 0;

            using (var db = new FitBiteDBContext())
            {
                var venta = new Venta()
                {
                    Fecha = DateOnly.FromDateTime(DateTime.Now),
                    MetodoPagoVenta = metodoPago
                };

                foreach (var car in cars)
                {
                    var producto = db.Productos.Find(car.IdProducto);

                    if (producto == null)
                        throw new ArgumentException("No existe el producto");

                    decimal stockActual = producto.StockActual;

                    if (stockActual < (decimal)car.Cantidad || car.Cantidad <= 0)
                        throw new ArgumentException($"No hay suficiente stock del producto o no se agrego la cantidad permitida {producto.Nombre}");
                    else if (producto.Activo == false)
                        throw new ArgumentException($"Producto: {producto.Nombre} inactivo");
                    else
                    {
                        var detalleVenta = new DetalleVenta()
                        {
                            ProductoId = producto.Id,
                            Cantidad = (decimal)car.Cantidad,
                            PrecioUnitario = producto.PrecioVenta,
                            SubTotal = producto.PrecioVenta * (decimal)car.Cantidad
                        };

                        MovimientoStockService.RegistrarMovimientoStock(db, $"Venta de Producto : {producto.Nombre}", (decimal)car.Cantidad, producto.Id, TipoMovimientoInventario.Salida);

                        venta.Detalles.Add(detalleVenta);

                        producto.StockActual -= (decimal)car.Cantidad;

                        sum += detalleVenta.SubTotal;
                    }
                }
                venta.Total = sum;
                db.Ventas.Add(venta);
                db.SaveChanges();
            }
        }
    }
}
