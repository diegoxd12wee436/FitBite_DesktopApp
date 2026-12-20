namespace FitBite_DesktopApp.UI.ViewModels
{
    // Boton rapido para completar el efectivo recibido.
    public sealed class MontoRapidoViewModel
    {
        public MontoRapidoViewModel(string texto, decimal monto, bool esExacto)
        {
            Texto = texto;
            Monto = monto;
            EsExacto = esExacto;
        }

        public string Texto { get; }
        public decimal Monto { get; }
        public bool EsExacto { get; }
        public string NombreAccesible => EsExacto ? "Usar monto exacto" : $"Usar {Texto}";
    }
}
