namespace FitBite_DesktopApp.UI.ViewModels
{
    // Pestana de estado de la pantalla Encargos. Estado null representa "Todos".
    public sealed class FiltroEncargoViewModel : ObservableObject
    {
        private bool _esSeleccionada;

        public FiltroEncargoViewModel(Domain.EstadoEncargo? estado, string nombre)
        {
            Estado = estado;
            Nombre = nombre;
        }

        public Domain.EstadoEncargo? Estado { get; }
        public string Nombre { get; }
        public bool EsSeleccionada => _esSeleccionada;
        public string NombreAccesible => _esSeleccionada
            ? $"{Nombre}, filtro seleccionado"
            : $"Ver encargos: {Nombre}";

        public void FijarSeleccionada(bool valor)
        {
            if (_esSeleccionada == valor)
                return;

            _esSeleccionada = valor;
            Avisar(nameof(EsSeleccionada));
            Avisar(nameof(NombreAccesible));
        }
    }
}
