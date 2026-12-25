namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un boton de la barra lateral (Vender, Encargos, Productos...).
    public sealed class ModuloNavegacionViewModel : ObservableObject
    {
        private bool _esActivo;
        private string _badgeTexto = string.Empty;

        public ModuloNavegacionViewModel(string clave, string titulo, string iconoClave, string descripcion)
        {
            Clave = clave;
            Titulo = titulo;
            IconoClave = iconoClave;
            Descripcion = descripcion;
        }

        public string Clave { get; }
        public string Titulo { get; }
        public string IconoClave { get; }
        public string Descripcion { get; }
        public bool EsActivo => _esActivo;
        public string BadgeTexto => _badgeTexto;
        public bool MostrarBadge => !string.IsNullOrEmpty(_badgeTexto);
        public string NombreAccesible => _esActivo ? $"{Titulo}, sección actual" : Titulo;

        public void FijarActivo(bool valor)
        {
            if (_esActivo == valor)
                return;

            _esActivo = valor;
            Avisar(nameof(EsActivo));
            Avisar(nameof(NombreAccesible));
        }

        public void FijarBadge(string? texto)
        {
            string nuevo = texto ?? string.Empty;
            if (_badgeTexto == nuevo)
                return;

            _badgeTexto = nuevo;
            Avisar(nameof(BadgeTexto));
            Avisar(nameof(MostrarBadge));
        }
    }
}
