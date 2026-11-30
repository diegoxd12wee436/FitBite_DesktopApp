using FitBite_DesktopApp.Domain;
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

            foreach(var car  in cars)
            {
                var producto = productoService.GetProductosId(car.IdProducto);

                
                if (producto == null)
                    throw new ArgumentException("No existe el producto");

                decimal stockActual = producto.StockActual;

                if (stockActual < (decimal)car.Cantidad || car.Cantidad <=0 )       
                    //no realizar 
                    throw new ArgumentException($"No hay suficiente stock del producto o no se agrego la cantidad permitida {producto.Nombre}");
                
                else if (producto.Activo == false)             
                    throw new ArgumentException($"Producto: {producto.Nombre} inactivo");
                
                else
                {
                    
                    sum += producto.PrecioVenta * (decimal)car.Cantidad;
                }             

                
            }




        }
    }
}
