namespace FitBite_DesktopApp.UI.ViewModels
{
    // Pestana de categoria del catalogo. Id 0 representa "Todos".
    public sealed class CategoriaFiltroViewModel : ObservableObject
    {
        private bool _esSeleccionada;

        public CategoriaFiltroViewModel(int id, string nombre)
        {
            Id = id;
            Nombre = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }
        public bool EsSeleccionada => _esSeleccionada;
        public string NombreAccesible => _esSeleccionada
            ? $"Categoría {Nombre}, seleccionada"
            : $"Ver categoría {Nombre}";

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
