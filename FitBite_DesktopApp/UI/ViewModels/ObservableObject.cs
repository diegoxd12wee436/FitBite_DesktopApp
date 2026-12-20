using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Base pequena para avisar a la interfaz cuando cambia un dato.
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool PonSiCambia<T>(ref T campo, T valor, [CallerMemberName] string? propiedad = null)
        {
            if (EqualityComparer<T>.Default.Equals(campo, valor))
                return false;

            campo = valor;
            Avisar(propiedad);
            return true;
        }

        protected void Avisar([CallerMemberName] string? propiedad = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));
    }
}
