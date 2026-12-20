using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un metodo de pago activo listo para el selector del ticket.
    public sealed class MetodoPagoOpcionViewModel : ObservableObject
    {
        private bool _esSeleccionado;

        public MetodoPagoOpcionViewModel(MetodoPago metodo)
        {
            Id = metodo.Id;
            Nombre = metodo.Nombre;
            EsPredeterminado = metodo.EsPredeterminado;

            string clave = Formato.NormalizarBusqueda(metodo.Nombre);
            EsEfectivo = clave.Contains("efectivo") || clave.Contains("contado");
            IconoClave = EsEfectivo
                ? "banknote"
                : clave.Contains("tarjeta")
                    ? "credit-card"
                    : clave.Contains("transferencia")
                        ? "landmark"
                        : "wallet";
        }

        public int Id { get; }
        public string Nombre { get; }
        public bool EsPredeterminado { get; }
        public bool EsEfectivo { get; }
        public string IconoClave { get; }

        public bool EsSeleccionado => _esSeleccionado;
        public string NombreAccesible => _esSeleccionado
            ? $"Método de pago {Nombre}, seleccionado"
            : $"Pagar con {Nombre}";

        public void FijarSeleccionado(bool valor)
        {
            if (_esSeleccionado == valor)
                return;

            _esSeleccionado = valor;
            Avisar(nameof(EsSeleccionado));
            Avisar(nameof(NombreAccesible));
        }
    }
}
