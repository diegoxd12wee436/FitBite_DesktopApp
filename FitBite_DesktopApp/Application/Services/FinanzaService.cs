using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;

namespace FitBite_DesktopApp.Application.Services
{
    public class FinanzaService
    {

        public void AgregarMovimienoFinanza(Finanzas movimiento)
        {
            //validaciones
            if (movimiento.Monto <= 0)
            {
                throw new ArgumentException("El monto no puede ser 0");
            }
            if (movimiento.Tipo == TipoMovimiento.Gasto && movimiento.CategoriaGasto == null)
            {
                throw new ArgumentException("Si es un gasto debe tener una categoria");
            }
            if (movimiento.Tipo == TipoMovimiento.Ingreso && movimiento.CategoriaGasto != null)
            {
                throw new ArgumentException("Si es un ingreso no debe tener una categoria");
            }

            using (var db = new FitBiteDBContext())
            {
                db.Finanzas.Add(movimiento);
                db.SaveChanges();
            }
        }



        public List<Finanzas> VerMovimientosFinazas(PeriodoResumen periodo)
        {
            var movimientos = new List<Finanzas>();
            using (var db = new FitBiteDBContext())
            {
                




                movimientos = db.Finanzas.ToList();
            }
            return movimientos;
        }


  



        
    }
}
