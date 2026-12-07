using System;
using System.Collections.Generic;
using System.Text;

namespace FitBite_DesktopApp.Domain
{
    public class Venta
    {
        public enum MetodoPago
        {
            Efectivo,
            Tarjeta,
            Transferencia,
            Fiado  //XD

        }



        public int Id { get; set; }
        public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Now); 
        public decimal Total { get; set; }
        public MetodoPago MetodoPagoVenta { get; set; } = MetodoPago.Efectivo;

        public bool Anulada { get; set; } = false;

        public List<DetallesVenta> detalleVenta { get; set; } = new List<DetallesVenta>();

    }
}
