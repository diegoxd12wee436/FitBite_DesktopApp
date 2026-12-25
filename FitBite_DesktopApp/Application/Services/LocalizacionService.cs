using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Domain;

namespace FitBite_DesktopApp.Application.Services
{
    // Reglas de las localizaciones (regiones) del negocio: Jinotepe, Managua y las que se agreguen.
    // Cada localizacion tiene su costo y precio por producto; el stock es compartido.
    public class LocalizacionService
    {
        private readonly IUnitOfWorkFactory _uowFactory;

        public LocalizacionService(IUnitOfWorkFactory uowFactory)
        {
            _uowFactory = uowFactory;
        }

        public async Task<List<Localizacion>> ObtenerTodasAsync(bool soloActivas = false, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Localizaciones.ObtenerTodasAsync(soloActivas, ct);
        }

        public async Task<Localizacion> ObtenerBaseAsync(CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            return await uow.Localizaciones.ObtenerBaseAsync(ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion principal.");
        }

        // Al agregar una region, los productos activos quedan disponibles con el costo y el
        // precio de la localizacion base para que despues se les ajuste el precio en bloque.
        public async Task<Localizacion> AgregarAsync(string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var existentes = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: false, ct);
            ValidarNombreUnico(limpio, existentes, idExcluir: null);

            var productos = await uow.Productos.ObtenerTodosAsync(ct);
            var baseActual = existentes.FirstOrDefault(l => l.EsBase);
            int idBase = baseActual?.Id ?? 0;

            var localizacion = new Localizacion
            {
                Nombre = limpio,
                Activa = true,
                EsBase = false
            };

            foreach (var producto in productos)
            {
                var precioBase = producto.ObtenerPrecioLocalizacion(idBase)
                    ?? producto.ObtenerPrecioBase();
                localizacion.PreciosProductos.Add(new ProductoLocalizacion
                {
                    ProductoId = producto.Id,
                    Costo = precioBase?.Costo ?? 0m,
                    Precio = precioBase?.Precio ?? 0m,
                    Disponible = producto.Activo
                });
            }

            await uow.Localizaciones.AgregarAsync(localizacion, ct);
            await uow.SaveChangesAsync(ct);
            return localizacion;
        }

        public async Task RenombrarAsync(int id, string nombre, CancellationToken ct = default)
        {
            string limpio = NormalizarNombre(nombre);

            using var uow = _uowFactory.Create();
            var localizacion = await uow.Localizaciones.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion que quieres renombrar.");
            var existentes = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: false, ct);
            ValidarNombreUnico(limpio, existentes, id);

            localizacion.Nombre = limpio;
            await uow.SaveChangesAsync(ct);
        }

        // La localizacion principal no se desactiva: siempre debe haber una base para vender.
        public async Task DesactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var localizacion = await uow.Localizaciones.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion que quieres desactivar.");

            if (localizacion.EsBase)
                throw new ReglaNegocioException("La localización principal no se puede desactivar; puedes marcar otra como principal.");

            localizacion.Activa = false;
            await uow.SaveChangesAsync(ct);
        }

        public async Task ReactivarAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var localizacion = await uow.Localizaciones.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion que quieres reactivar.");

            localizacion.Activa = true;

            // Si a algun producto le falta el precio de esta region, se copia el de la base.
            var productos = await uow.Productos.ObtenerTodosAsync(ct);
            var baseActual = (await uow.Localizaciones.ObtenerTodasAsync(soloActivas: false, ct))
                .FirstOrDefault(l => l.EsBase);
            int idBase = baseActual?.Id ?? 0;

            foreach (var producto in productos)
            {
                if (producto.ObtenerPrecioLocalizacion(id) is not null)
                    continue;

                var precioBase = producto.ObtenerPrecioLocalizacion(idBase)
                    ?? producto.ObtenerPrecioBase();

                localizacion.PreciosProductos.Add(new ProductoLocalizacion
                {
                    ProductoId = producto.Id,
                    Costo = precioBase?.Costo ?? 0m,
                    Precio = precioBase?.Precio ?? 0m,
                    Disponible = producto.Activo
                });
            }

            await uow.SaveChangesAsync(ct);
        }

        // Cambia cual localizacion es la principal (la que se usa por defecto al vender).
        public async Task EstablecerBaseAsync(int id, CancellationToken ct = default)
        {
            using var uow = _uowFactory.Create();
            var nuevas = await uow.Localizaciones.ObtenerTodasAsync(soloActivas: false, ct);
            var localizacion = nuevas.FirstOrDefault(l => l.Id == id)
                ?? throw new NoEncontradoException("No se encontro la localizacion que quieres marcar como principal.");

            if (!localizacion.Activa)
                throw new ReglaNegocioException("No puedes marcar una localización inactiva como principal.");
            if (localizacion.EsBase)
                return;

            var anterior = nuevas.FirstOrDefault(l => l.EsBase);
            if (anterior != null)
            {
                var rastreadaAnterior = await uow.Localizaciones.ObtenerPorIdAsync(anterior.Id, ct);
                if (rastreadaAnterior != null)
                    rastreadaAnterior.EsBase = false;
            }

            var rastreadaNueva = await uow.Localizaciones.ObtenerPorIdAsync(id, ct)
                ?? throw new NoEncontradoException("No se encontro la localizacion que quieres marcar como principal.");
            rastreadaNueva.EsBase = true;
            await uow.SaveChangesAsync(ct);
        }

        private static string NormalizarNombre(string? nombre)
        {
            string limpio = (nombre ?? string.Empty).Trim();
            if (limpio.Length == 0)
                throw new ReglaNegocioException("El nombre de la localización es obligatorio.");
            if (limpio.Length > 80)
                throw new ReglaNegocioException("El nombre de la localización no puede tener más de 80 caracteres.");
            return limpio;
        }

        private static void ValidarNombreUnico(string nombre, List<Localizacion> existentes, int? idExcluir)
        {
            bool repetido = existentes.Any(l =>
                l.Id != idExcluir
                && string.Equals(l.Nombre.Trim(), nombre, StringComparison.CurrentCultureIgnoreCase));
            if (repetido)
                throw new ReglaNegocioException($"Ya existe una localización llamada «{nombre}».");
        }
    }
}
