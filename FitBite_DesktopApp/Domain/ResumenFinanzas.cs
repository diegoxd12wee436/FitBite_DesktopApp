using System;
using System.Collections.Generic;
using System.Text;

namespace FitBite_DesktopApp.Domain
{


    public enum PeriodoResumen
    {
        Diario,
        Semanal,
        Mensual,
        Anual
    }
    public class ResumenFinanzas
    {
        public int Id { get; set; }
        public PeriodoResumen Periodo { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal TotalGastos { get; set; }
        public decimal TotalBalance { get; set; }


    }
}
