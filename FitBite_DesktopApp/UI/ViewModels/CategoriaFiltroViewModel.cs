namespace FitBite_DesktopApp.UI.ViewModels
{
    // Pestana de categoria del catalogo. Id 0 representa "Todos".
    public sealed class CategoriaFiltroViewModel : ObservableObject
    {
        private bool _esSeleccionada;

        public CategoriaFiltroViewModel(int id, string nombre, int cantidad = 0)
        {
            Id = id;
            Nombre = nombre;
            Cantidad = cantidad;
        }

        public int Id { get; }
        public string Nombre { get; }
        public int Cantidad { get; }
        public string CantidadTexto => Cantidad.ToString();
        public string IconoClave => Id == 0 ? "utensils" : "tag";
        public bool EsSeleccionada => _esSeleccionada;
        public string NombreAccesible
        {
            get
            {
                string conteo = Cantidad == 1 ? "1 producto" : $"{Cantidad} productos";
                return _esSeleccionada
                    ? $"Categoría {Nombre}, {conteo}, seleccionada"
                    : $"Ver categoría {Nombre}, {conteo}";
            }
        }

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
