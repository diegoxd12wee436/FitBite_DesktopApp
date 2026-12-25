using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;

namespace FitBite_DesktopApp.UI.ViewModels
{
    // Un encargo en la lista: datos ya formateados y banderas para la vista.
    public sealed class EncargoItemViewModel
    {
        public EncargoItemViewModel(Encargo encargo, string simboloMoneda)
        {
            Id = encargo.Id;
            Cliente = encargo.Cliente;
            Telefono = encargo.Telefono;
            Descripcion = encargo.Descripcion;
            Cantidad = encargo.Cantidad;
            PrecioTotal = encargo.PrecioTotal;
            FechaPedido = encargo.FechaPedido;
            FechaEntrega = encargo.FechaEntrega;
            Notas = encargo.Notas;
            Estado = encargo.Estado;

            PrecioTotalTexto = PrecioTotal > 0
                ? Formato.Moneda(PrecioTotal, simboloMoneda)
                : "Sin cobro";
            CantidadTexto = Formato.Cantidad(Cantidad);
            FechaPedidoTexto = $"Pedido: {Formato.FechaCorta(FechaPedido)}";

            // La entrega se resume respecto a hoy para detectar pendientes atrasados de un vistazo.
            DateOnly hoy = DateOnly.FromDateTime(DateTime.Now);
            if (FechaEntrega is DateOnly fecha)
            {
                if (Estado == EstadoEncargo.Pendiente && fecha < hoy)
                {
                    FechaEntregaTexto = "Entrega: vencida";
                    EntregaVencida = true;
                }
                else if (fecha == hoy)
                {
                    FechaEntregaTexto = "Entrega: hoy";
                }
                else if (fecha == hoy.AddDays(1))
                {
                    FechaEntregaTexto = "Entrega: mañana";
                }
                else
                {
                    FechaEntregaTexto = $"Entrega: {Formato.FechaCorta(fecha)}";
                }
            }
            else
            {
                FechaEntregaTexto = "Entrega: sin fecha";
            }
        }

        public int Id { get; }
        public string Cliente { get; }
        public string? Telefono { get; }
        public string Descripcion { get; }
        public decimal Cantidad { get; }
        public decimal PrecioTotal { get; }
        public DateOnly FechaPedido { get; }
        public DateOnly? FechaEntrega { get; }
        public string? Notas { get; }
        public EstadoEncargo Estado { get; }

        public string PrecioTotalTexto { get; }
        public string CantidadTexto { get; }
        public string FechaPedidoTexto { get; }
        public string FechaEntregaTexto { get; }
        public bool EntregaVencida { get; }

        public bool TieneTelefono => !string.IsNullOrWhiteSpace(Telefono);
        public bool TieneNotas => !string.IsNullOrWhiteSpace(Notas);
        public bool TienePrecio => PrecioTotal > 0;
        public bool EsPendiente => Estado == EstadoEncargo.Pendiente;
        public bool EsEntregado => Estado == EstadoEncargo.Entregado;
        public bool EsCancelado => Estado == EstadoEncargo.Cancelado;
        public string TelefonoTexto => TieneTelefono ? $"Tel. {Telefono}" : string.Empty;

        public string EstadoTexto => Estado switch
        {
            EstadoEncargo.Entregado => "Entregado",
            EstadoEncargo.Cancelado => "Cancelado",
            _ => "Pendiente"
        };

        public string Inicial => string.IsNullOrWhiteSpace(Cliente)
            ? "?"
            : char.ToUpperInvariant(Cliente.Trim()[0]).ToString();

        public string MetaTexto =>
            $"Cantidad {CantidadTexto} · {FechaPedidoTexto} · {FechaEntregaTexto}";

        public string NombreEditarAccesible => $"Editar encargo de {Cliente}";
        public string NombreEntregarAccesible => $"Entregar encargo de {Cliente}";
        public string NombreCancelarAccesible => $"Cancelar encargo de {Cliente}";
    }
}
