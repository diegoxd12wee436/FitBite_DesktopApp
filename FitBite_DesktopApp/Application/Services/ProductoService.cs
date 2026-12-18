using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure;

namespace FitBite_DesktopApp.Application.Services
{
    public class ProductoService
    {
        // 1. Agregar un producto a la base de datos
        public void AgregarProducto(Producto product)
        {
            if (product == null || string.IsNullOrEmpty(product.Nombre))
            {
                throw new ArgumentNullException("El producto no puede ser nulo (tiene que agregar un producto)");
            }

            using (var db = new FitBiteDBContext())
            {
                db.Productos.Add(product);
                db.SaveChanges();
            }
        }

        // 2. Mostrar todos los productos activos
        public List<Producto> GetProductosActivos()
        {
            using (var db = new FitBiteDBContext())
            {
                return db.Productos.Where(p => p.Activo).ToList();
            }
        }

        // 3. Buscar un producto por su id
        public Producto? GetProductosId(int id)
        {
            using (var db = new FitBiteDBContext())
            {
                return db.Productos?.Find(id);
            }
        }

        // Desactivar producto (baja logica: no se borra, solo se marca inactivo)
        public void DesactivarProducto(int id)
        {
            using (var db = new FitBiteDBContext())
            {
                var producto = db.Productos.Find(id);
                if (producto != null)
                {
                    producto.Activo = false;
                    db.SaveChanges();
                }
            }
        }

        // 4. Modificar un producto
        public void ModificarProducto(Producto product)
        {
            using (var db = new FitBiteDBContext())
            {
                var productExistente = db.Productos.Find(product.Id);
                if (productExistente != null)
                {
                    productExistente.Nombre = product.Nombre;
                    productExistente.CostoUnitario = product.CostoUnitario;
                    productExistente.PrecioVenta = product.PrecioVenta;
                    productExistente.StockActual = product.StockActual;
                    productExistente.StockMinimo = product.StockMinimo;
                    productExistente.Activo = product.Activo;
                    productExistente.UnidadMedida = product.UnidadMedida;
                    productExistente.CategoriaId = product.CategoriaId;

                    db.SaveChanges();
                }
            }
        }

        // Obtener productos con stock bajo
        public List<Producto> GetProductosStockMin()
        {
            using (var db = new FitBiteDBContext())
            {
                return db.Productos.Where(p => p.StockActual <= p.StockMinimo && p.Activo).ToList();
            }
        }
    }
}
