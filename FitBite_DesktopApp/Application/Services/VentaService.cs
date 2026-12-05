using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using System;
using System.Collections.Generic;
using System.Text;

namespace FitBite_DesktopApp.Application.Services
{
    public class VentaService
    {

        public void VentaARealizar(List<Carrito> cars , Venta.MetodoPago metodoPago)
        {
            if (cars == null || cars.Count == 0) throw new ArgumentException("No se agrego ningun producto al carrito"); 

           
            var productoService = new ProductoService();

            decimal sum = 0;

            using (var db = new FitBiteDBContext())
            {
                //creo un objeto de tipo venta para agregarlo a la base de datos
                var venta = new Venta()
                {
                    Fecha = DateTime.Now,
                    MetodoPagoVenta = metodoPago
                };


                

                foreach (var car in cars)
                {
                    var producto = db.Productos.Find(car.IdProducto);


                    if (producto == null)
                        throw new ArgumentException("No existe el producto");

                    decimal stockActual = producto.StockActual;

                    if (stockActual < (decimal)car.Cantidad || car.Cantidad <= 0)
                        //no realizar 
                        throw new ArgumentException($"No hay suficiente stock del producto o no se agrego la cantidad permitida {producto.Nombre}");

                    else if (producto.Activo == false)
                        throw new ArgumentException($"Producto: {producto.Nombre} inactivo");

                    else
                    {
                        //creo un objeto de tipo DetallesVenta para agregarlo a la venta
                        var detalleVenta = new DetallesVenta()
                        {
                            ProductoId = producto.Id,
                            Cantidad = (decimal)car.Cantidad,
                            PrecioUnitario = producto.PrecioVenta,
                            SubTotal = producto.PrecioVenta * (decimal)car.Cantidad
                        };

                        //registro el movimiento del stock de los productos vendidos
                        
                        MovimientoStockService.RegistrarMovimientoStock(db, $"Venta de Producto : {producto.Nombre}", (decimal)car.Cantidad, producto.Id, TiposMovimientoInventario.Salida);

                        venta.detalleVenta.Add(detalleVenta);
                        //descuennto de la base de datos el stock actual del producto

                        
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
