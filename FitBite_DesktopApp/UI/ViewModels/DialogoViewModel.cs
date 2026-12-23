namespace FitBite_DesktopApp.UI.ViewModels
{
    // Estado compartido de los dialogos (exito, error o confirmacion).
    // Los modulos nuevos lo reutilizan con el control DialogoModal.
    public sealed class DialogoViewModel : ObservableObject
    {
        private bool _visible;
        private TipoDialogo _tipo = TipoDialogo.Exito;
        private string _titulo = string.Empty;
        private string _mensaje = string.Empty;
        private string _detalle = string.Empty;
        private string _textoPrimario = "Entendido";
        private Func<Task>? _accionPrimaria;

        public DialogoViewModel()
        {
            PrimarioCommand = new AsyncRelayCommand(_ => EjecutarPrimarioAsync());
            SecundarioCommand = new RelayCommand(_ => Cerrar());
        }

        public AsyncRelayCommand PrimarioCommand { get; }
        public RelayCommand SecundarioCommand { get; }

        public bool Visible => _visible;
        public TipoDialogo Tipo => _tipo;
        public string Titulo => _titulo;
        public string Mensaje => _mensaje;
        public string Detalle => _detalle;
        public bool TieneDetalle => !string.IsNullOrWhiteSpace(_detalle);
        public string TextoPrimario => _textoPrimario;

        public bool TieneSecundario => _tipo is TipoDialogo.Confirmacion or TipoDialogo.ConfirmacionPrimaria;
        public bool EsPeligro => _tipo is TipoDialogo.Error or TipoDialogo.Confirmacion;
        public bool EsConfirmacionPeligro => _tipo == TipoDialogo.Confirmacion;
        public bool EsConfirmacionPrimaria => _tipo == TipoDialogo.ConfirmacionPrimaria;
        public bool EsSoloAceptar => !TieneSecundario;

        public string IconoClave => _tipo switch
        {
            TipoDialogo.Exito => "circle-check",
            TipoDialogo.Error => "circle-alert",
            _ => "circle-help"
        };

        public void Exito(string titulo, string mensaje, string detalle = "") =>
            Abrir(TipoDialogo.Exito, titulo, mensaje, detalle, "Entendido", null);

        public void Error(string titulo, string mensaje, string detalle = "") =>
            Abrir(TipoDialogo.Error, titulo, mensaje, detalle, "Entendido", null);

        public void Confirmar(string titulo, string mensaje, string detalle, string textoPrimario, Func<Task> accion) =>
            Abrir(TipoDialogo.Confirmacion, titulo, mensaje, detalle, textoPrimario, accion);

        public void ConfirmarPrimario(string titulo, string mensaje, string detalle, string textoPrimario, Func<Task> accion) =>
            Abrir(TipoDialogo.ConfirmacionPrimaria, titulo, mensaje, detalle, textoPrimario, accion);

        public void Cerrar()
        {
            if (!_visible && _accionPrimaria is null)
                return;

            _visible = false;
            _accionPrimaria = null;
            Avisar(nameof(Visible));
        }

        private void Abrir(TipoDialogo tipo, string titulo, string mensaje, string detalle, string textoPrimario, Func<Task>? accion)
        {
            _tipo = tipo;
            _titulo = titulo ?? string.Empty;
            _mensaje = mensaje ?? string.Empty;
            _detalle = detalle ?? string.Empty;
            _textoPrimario = textoPrimario;
            _accionPrimaria = accion;
            _visible = true;

            Avisar(nameof(Visible));
            Avisar(nameof(Tipo));
            Avisar(nameof(Titulo));
            Avisar(nameof(Mensaje));
            Avisar(nameof(Detalle));
            Avisar(nameof(TieneDetalle));
            Avisar(nameof(TextoPrimario));
            Avisar(nameof(TieneSecundario));
            Avisar(nameof(EsPeligro));
            Avisar(nameof(EsConfirmacionPeligro));
            Avisar(nameof(EsConfirmacionPrimaria));
            Avisar(nameof(EsSoloAceptar));
            Avisar(nameof(IconoClave));
        }

        private async Task EjecutarPrimarioAsync()
        {
            var accion = _accionPrimaria;
            Cerrar();
            if (accion != null)
                await accion();
        }
    }
}
