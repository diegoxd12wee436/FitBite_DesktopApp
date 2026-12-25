using System.Windows.Input;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Comando asincronico que evita ejecutar dos veces la misma accion (por ejemplo, doble clic en Cobrar).
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<object?, Task> _ejecutar;
        private readonly Func<object?, bool>? _puedeEjecutar;
        private bool _ejecutando;

        public AsyncRelayCommand(Func<object?, Task> ejecutar, Func<object?, bool>? puedeEjecutar = null)
        {
            _ejecutar = ejecutar;
            _puedeEjecutar = puedeEjecutar;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parametro) => !_ejecutando && (_puedeEjecutar?.Invoke(parametro) ?? true);

        public async void Execute(object? parametro)
        {
            if (!CanExecute(parametro))
                return;

            _ejecutando = true;
            AvisarCambio();
            try
            {
                await _ejecutar(parametro);
            }
            finally
            {
                _ejecutando = false;
                AvisarCambio();
            }
        }

        public void AvisarCambio() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
