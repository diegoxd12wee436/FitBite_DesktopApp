namespace FitBite_DesktopApp.UI.ViewModels
{
    // Una categoria en el panel de gestion: nombre editable, estado y cuantos productos la usan.
    public sealed class CategoriaGestionViewModel : ObservableObject
    {
        private bool _enEdicion;
        private string _nombreEditable;
        private bool _errorNombre;

        public CategoriaGestionViewModel(int id, string nombre, bool activa, int totalProductos)
        {
            Id = id;
            Nombre = nombre;
            Activa = activa;
            TotalProductos = totalProductos;
            _nombreEditable = nombre;
        }

        public int Id { get; }
        public string Nombre { get; }
        public bool Activa { get; }
        public int TotalProductos { get; }

        public bool EsActiva => Activa;
        public bool EsInactiva => !Activa;
        public string ProductosTexto => TotalProductos == 1 ? "1 producto" : $"{TotalProductos} productos";

        public bool EnEdicion
        {
            get => _enEdicion;
            private set => PonSiCambia(ref _enEdicion, value);
        }

        public string NombreEditable
        {
            get => _nombreEditable;
            set => PonSiCambia(ref _nombreEditable, value ?? string.Empty);
        }

        public bool ErrorNombre
        {
            get => _errorNombre;
            set => PonSiCambia(ref _errorNombre, value);
        }

        public string NombreRenombrarAccesible => $"Renombrar categoría {Nombre}";
        public string NombreDesactivarAccesible => $"Desactivar categoría {Nombre}";
        public string NombreReactivarAccesible => $"Reactivar categoría {Nombre}";
        public string NombreGuardarAccesible => $"Guardar nombre de {Nombre}";
        public string NombreCancelarEdicionAccesible => $"Cancelar cambio de nombre de {Nombre}";

        public void IniciarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = true;
        }

        public void CancelarEdicion()
        {
            NombreEditable = Nombre;
            ErrorNombre = false;
            EnEdicion = false;
        }
    }
}
