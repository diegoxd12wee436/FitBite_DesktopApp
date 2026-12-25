using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Metodos de pago editables. Siempre debe existir uno activo y predeterminado.
    public class MetodoPagoService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public MetodoPagoService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<MetodoPago>> ObtenerTodosAsync(bool soloActivos = true, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.MetodosPago.ObtenerTodosAsync(soloActivos, ct);
        }

        public async Task<MetodoPago> ObtenerPredeterminadoAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.MetodosPago.ObtenerPredeterminadoAsync(ct)
                ?? throw new NoEncontradoException("No hay un metodo de pago predeterminado configurado.");
        }

        public async Task<MetodoPago> AgregarAsync(string nombre, bool esPredeterminado = false, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var todos = await uow.MetodosPago.ObtenerTodosRastreadosAsync(ct);

            if (todos.Any(m => string.Equals(m.Nombre, limpio, StringComparison.OrdinalIgnoreCase)))
                throw new ReglaNegocioException($"Ya existe un metodo de pago llamado '{limpio}'.");

            // Si no habia ninguno activo, el nuevo pasa a ser el predeterminado.
            bool seraPredeterminado = esPredeterminado || !todos.Any(m => m.Activo);
            if (seraPredeterminado)
            {
                foreach (var metodo in todos)
                {
                    metodo.EsPredeterminado = false;
                }
            }

            var nuevo = new MetodoPago
            {
                Nombre = limpio,
                Activo = true,
                EsPredeterminado = seraPredeterminado
            };

            await uow.MetodosPago.AgregarAsync(nuevo, ct);
            await uow.SaveChangesAsync(ct);
            return nuevo;
        }

        public async Task RenombrarAsync(int id, string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var todos = await uow.MetodosPago.ObtenerTodosRastreadosAsync(ct);
            var metodo = todos.FirstOrDefault(m => m.Id == id)
                ?? throw new NoEncontradoException("No se encontro el metodo de pago.");

            if (todos.Any(m => m.Id != id && string.Equals(m.Nombre, limpio, StringComparison.OrdinalIgnoreCase)))
                throw new ReglaNegocioException($"Ya existe un metodo de pago llamado '{limpio}'.");

            metodo.Nombre = limpio;
            await uow.SaveChangesAsync(ct);
        }

        public async Task EstablecerPredeterminadoAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var todos = await uow.MetodosPago.ObtenerTodosRastreadosAsync(ct);
            var elegido = todos.FirstOrDefault(m => m.Id == id)
                ?? throw new NoEncontradoException("No se encontro el metodo de pago.");

            if (!elegido.Activo)
                throw new ReglaNegocioException("No puedes marcar como predeterminado un metodo de pago inactivo.");

            foreach (var metodo in todos)
            {
                metodo.EsPredeterminado = metodo.Id == id;
            }

            await uow.SaveChangesAsync(ct);
        }

        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var todos = await uow.MetodosPago.ObtenerTodosRastreadosAsync(ct);
            var metodo = todos.FirstOrDefault(m => m.Id == id)
                ?? throw new NoEncontradoException("No se encontro el metodo de pago.");

            if (!metodo.Activo)
                return;

            if (metodo.EsPredeterminado)
                throw new ReglaNegocioException("Antes de desactivar este metodo, elige otro como predeterminado.");

            if (todos.Count(m => m.Activo) <= 1)
                throw new ReglaNegocioException("Debe quedar al menos un metodo de pago activo.");

            metodo.Activo = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var metodo = await uow.MetodosPago.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro el metodo de pago.");

            metodo.Activo = true;
            await uow.SaveChangesAsync(ct);
        }

        private static string NormalizarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ReglaNegocioException("El nombre del metodo de pago es obligatorio.");
            return nombre.Trim();
        }
    }
}
