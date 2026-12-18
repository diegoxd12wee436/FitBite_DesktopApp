using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Pedidos especiales fuera del catalogo. No tocan stock ni movimientos de inventario.
    // Al entregar uno con precio, se registra el ingreso en Finanzas con categoria "Encargos".
    public class EncargoService
    {
        public const string CategoriaEncargos = "Encargos";

        private readonly IUnitOfWorkFactory _uowFactory;

        public EncargoService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<Encargo> AgregarAsync(Encargo encargo, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(encargo);
            ValidarDatos(encargo);

            // Un encargo nuevo siempre nace pendiente y sin ingreso asociado.
            encargo.Id = 0;
            encargo.Estado = EstadoEncargo.Pendiente;
            encargo.FinanzaId = null;
            encargo.Finanza = null;

            using var uow = _uowFactory.Create();
            await uow.Encargos.AgregarAsync(encargo, ct);
            await uow.SaveChangesAsync(ct);
            return encargo;
        }

        public async Task ModificarAsync(Encargo encargo, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(encargo);
            ValidarDatos(encargo);

            using var uow = _uowFactory.Create();
            var existente = await uow.Encargos.ObtenerPorIdAsync(encargo.Id, ct)
                ?? throw new NoEncontradoException("No se encontro el encargo que quieres modificar.");

            if (existente.Estado != EstadoEncargo.Pendiente)
                throw new ReglaNegocioException("Solo se puede modificar un encargo pendiente.");

            existente.Cliente = encargo.Cliente;
            existente.Telefono = encargo.Telefono;
            existente.Descripcion = encargo.Descripcion;
            existente.Cantidad = encargo.Cantidad;
            existente.PrecioTotal = encargo.PrecioTotal;
            existente.FechaPedido = encargo.FechaPedido;
            existente.FechaEntrega = encargo.FechaEntrega;
            existente.Notas = encargo.Notas;

            await uow.SaveChangesAsync(ct);
        }

        public async Task<List<Encargo>> ObtenerTodosAsync(EstadoEncargo? estado = null, CancellationToken ct = default)
        {
            if (estado.HasValue && !Enum.IsDefined(estado.Value))
                throw new ReglaNegocioException("El estado del encargo no es valido.");

            using var uow = _uowFactory.Create();
            return await uow.Encargos.ObtenerTodosAsync(estado, ct);
        }

        // Marca el encargo como entregado y, si tiene precio, genera el ingreso en Finanzas.
        public async Task<Encargo> EntregarAsync(int id, DateOnly? fechaEntrega = null, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var encargo = await uow.Encargos.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el encargo que quieres entregar.");

            if (encargo.Estado == EstadoEncargo.Entregado)
                throw new ReglaNegocioException("El encargo ya fue entregado.");
            if (encargo.Estado == EstadoEncargo.Cancelado)
                throw new ReglaNegocioException("No se puede entregar un encargo cancelado.");

            var entrega = fechaEntrega ?? DateOnly.FromDateTime(DateTime.Now);
            if (entrega < encargo.FechaPedido)
                throw new ReglaNegocioException("La fecha de entrega no puede ser anterior a la fecha del pedido.");

            if (encargo.PrecioTotal > 0)
            {
                var categoria = await uow.CategoriasFinanza.ObtenerPorNombreAsync(CategoriaEncargos, TipoMovimiento.Ingreso, ct)
                    ?? throw new ReglaNegocioException("No existe la categoria de ingreso 'Encargos'. Crea una para registrar ingresos por encargos.");

                if (!categoria.Activo)
                    throw new ReglaNegocioException("La categoria de ingreso 'Encargos' esta inactiva. Reactivala para entregar encargos con cobro.");

                var ingreso = new Finanza
                {
                    Fecha = entrega,
                    Tipo = TipoMovimiento.Ingreso,
                    Monto = encargo.PrecioTotal,
                    Descripcion = $"Encargo #{encargo.Id}: {encargo.Descripcion} ({encargo.Cliente})",
                    CategoriaFinanzaId = categoria.Id
                };

                await uow.Finanzas.AgregarAsync(ingreso, ct);
                encargo.Finanza = ingreso;
            }

            encargo.FechaEntrega = entrega;
            encargo.Estado = EstadoEncargo.Entregado;

            // Un solo SaveChanges: el encargo entregado y su ingreso se guardan juntos o nada.
            await uow.SaveChangesAsync(ct);
            return encargo;
        }

        public async Task<Encargo> CancelarAsync(int id, string? motivo = null, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var encargo = await uow.Encargos.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el encargo que quieres cancelar.");

            if (encargo.Estado == EstadoEncargo.Entregado)
                throw new ReglaNegocioException("No se puede cancelar un encargo ya entregado.");
            if (encargo.Estado == EstadoEncargo.Cancelado)
                throw new ReglaNegocioException("El encargo ya fue cancelado.");

            encargo.Estado = EstadoEncargo.Cancelado;

            if (!string.IsNullOrWhiteSpace(motivo))
            {
                string texto = $"Cancelado: {motivo.Trim()}";
                encargo.Notas = string.IsNullOrWhiteSpace(encargo.Notas) ? texto : $"{encargo.Notas} | {texto}";
            }

            await uow.SaveChangesAsync(ct);
            return encargo;
        }

        private static void ValidarDatos(Encargo encargo)
        {
            if (string.IsNullOrWhiteSpace(encargo.Cliente))
                throw new ReglaNegocioException("El nombre del cliente es obligatorio.");
            if (string.IsNullOrWhiteSpace(encargo.Descripcion))
                throw new ReglaNegocioException("La descripcion del encargo es obligatoria.");
            if (encargo.Cantidad <= 0)
                throw new ReglaNegocioException("La cantidad del encargo debe ser mayor a cero.");
            if (encargo.PrecioTotal < 0)
                throw new ReglaNegocioException("El precio total no puede ser negativo.");

            if (encargo.FechaPedido == default)
                encargo.FechaPedido = DateOnly.FromDateTime(DateTime.Now);

            if (encargo.FechaEntrega.HasValue && encargo.FechaEntrega.Value < encargo.FechaPedido)
                throw new ReglaNegocioException("La fecha de entrega no puede ser anterior a la fecha del pedido.");

            encargo.Cliente = encargo.Cliente.Trim();
            encargo.Telefono = Limpiar(encargo.Telefono);
            encargo.Descripcion = encargo.Descripcion.Trim();
            encargo.Notas = Limpiar(encargo.Notas);
        }

        private static string? Limpiar(string? texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }
    }
}
