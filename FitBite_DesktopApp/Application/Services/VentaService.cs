using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace FitBite_DesktopApp.Application.Services
{
    public class VentaService
    {

        //Anular Venta

        public void AnularVenta(int VentaId)
        {
            using(var db = new FitBiteDBContext())
            {
                var ventaAnular = db.Ventas.Include(v => v.detalleVenta).FirstOrDefault(v => v.Id == VentaId);

                if (ventaAnular == null)
                    throw new ArgumentException("NO SE ENCONTRO NINGUNA VENTA CON ESE ID");
                if(ventaAnular.Anulada == true)
                        throw new ArgumentException("La venta ya fue anulada");

                ventaAnular.Anulada = true;

                foreach( var detalle in ventaAnular.detalleVenta)
                {
                    //restablezco el stock
                    var producto = db.Productos.Find(detalle.ProductoId);
                    if(producto == null)
                        throw new ArgumentException("No se encontro el producto para restablecer el stock");

                    producto.StockActual += detalle.Cantidad;

                    MovimientoStockService.RegistrarMovimientoStock(db, $"Anulacion de venta de producto: {producto.Nombre}", detalle.Cantidad, producto.Id, TiposMovimientoInventario.Entrada);


                }
                db.SaveChanges();



            }

        }

        //filtrar ventas pro fecha

        public List<Venta> FiltrarVentasRead(DateOnly date,bool mostrarTodas)
        {
            var ventasFiltradas = new List<Venta>();
            using (var db = new FitBiteDBContext())
            {

                if (mostrarTodas == true)
                    ventasFiltradas = db.Ventas.Include(v => v.detalleVenta).Where(v => v.Fecha == date).ToList();
                else
                    ventasFiltradas = db.Ventas.Include(v => v.detalleVenta).Where(v => v.Fecha == date && v.Anulada == false).ToList();
            }
            return ventasFiltradas;
        }

        //Realizar venta

        public void VentaARealizar(List<Carrito> cars , Venta.MetodoPago metodoPago)
        {
            if (cars == null || cars.Count == 0) throw new ArgumentException("No se agrego ningun producto al carrito");           
            

            decimal sum = 0;

            using (var db = new FitBiteDBContext())
            {
                //creo un objeto de tipo venta para agregarlo a la base de datos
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
