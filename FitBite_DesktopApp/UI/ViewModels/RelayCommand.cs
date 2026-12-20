using System.Windows.Input;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Comando sincronico simple para botones de la interfaz.
    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _ejecutar;
        private readonly Func<object?, bool>? _puedeEjecutar;

        public RelayCommand(Action<object?> ejecutar, Func<object?, bool>? puedeEjecutar = null)
        {
            _ejecutar = ejecutar;
            _puedeEjecutar = puedeEjecutar;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parametro) => _puedeEjecutar?.Invoke(parametro) ?? true;

        public void Execute(object? parametro) => _ejecutar(parametro);

        public void AvisarCambio() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
