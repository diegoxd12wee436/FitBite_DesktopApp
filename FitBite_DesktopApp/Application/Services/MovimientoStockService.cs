using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;
using System;
using System.Collections.Generic;
using System.Text;
using System.Timers;

namespace FitBite_DesktopApp.Application.Services
{
    public class MovimientoStockService
    {



        public static void RegistrarMovimientoStock(FitBiteDBContext db,string motivoMensaje , decimal cantidad, int productoId, TiposMovimientoInventario type)
        {


            var movimientoStock = new MovimientoInventario()
            {
                Tipo = type,
                Cantidad = cantidad,
                Motivo = motivoMensaje,
                ProductoId = productoId
            };

            //ahora los intancio para que se guarden en la base de datos
            db.MovimientosInventario.Add(movimientoStock);
            //No los guardo porque los guardara otro servicio que llame a este metodo



        }
    }
}
