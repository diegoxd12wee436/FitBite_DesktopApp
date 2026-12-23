namespace FitBite_DesktopApp.UI.ViewModels
{
    // Pestana simple (periodo de finanzas, filtro de inventario, seccion de empleados).
    public sealed class PestanaViewModel : ObservableObject
    {
        private bool _esSeleccionada;

        public PestanaViewModel(string clave, string texto)
        {
            Clave = clave;
            Texto = texto;
        }

        public string Clave { get; }
        public string Texto { get; }
        public bool EsSeleccionada => _esSeleccionada;
        public string NombreAccesible => _esSeleccionada ? $"{Texto}, seleccionada" : $"Ver {Texto}";

        public void FijarSeleccionada(bool valor)
        {
            if (_esSeleccionada == valor)
                return;

            _esSeleccionada = valor;
            Avisar(nameof(EsSeleccionada));
            Avisar(nameof(NombreAccesible));
        }
    }

    // Opcion para los ComboBox de la interfaz: id real y texto visible.
    public sealed class OpcionComboViewModel
    {
        public OpcionComboViewModel(int id, string nombre)
        {
            Id = id;
            Nombre = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }

        public override string ToString() => Nombre;
    }
}
