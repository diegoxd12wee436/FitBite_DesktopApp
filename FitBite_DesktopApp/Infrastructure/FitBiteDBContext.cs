using FitBite_DesktopApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure
{
    public class FitBiteDBContext : DbContext
    {
        public FitBiteDBContext(DbContextOptions<FitBiteDBContext> options) : base(options) { }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // Cantidades (stock, unidades, etc.): decimal en dominio y double en SQLite.
            // El dinero se configura propiedad por propiedad para guardarse en centavos (long).
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Categoria>(e =>
            {
                e.Property(c => c.Nombre).IsRequired().HasMaxLength(80);
                e.HasIndex(c => c.Nombre).IsUnique();
            });

            modelBuilder.Entity<Localizacion>(e =>
            {
                e.Property(l => l.Nombre).IsRequired().HasMaxLength(80);
                e.HasIndex(l => l.Nombre).IsUnique();

                // Semilla editable: Jinotepe es la localizacion base y Managua la segunda region.
                e.HasData(
                    new Localizacion { Id = 1, Nombre = "Jinotepe", Activa = true, EsBase = true },
                    new Localizacion { Id = 2, Nombre = "Managua", Activa = true, EsBase = false });
            });

            modelBuilder.Entity<Producto>(e =>
            {
                e.Property(p => p.Nombre).IsRequired().HasMaxLength(120);
                e.Property(p => p.ImagenRuta).HasMaxLength(400);

                e.HasOne(p => p.Categoria)
                    .WithMany(c => c.Productos)
                    .HasForeignKey(p => p.CategoriaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(p => p.Activo);
            });

            modelBuilder.Entity<ProductoLocalizacion>(e =>
            {
                // Dinero por localizacion: decimal en dominio <-> centavos (long) en la base.
                e.Property(p => p.Costo).HasConversion<DineroCentavosConverter>();
                e.Property(p => p.Precio).HasConversion<DineroCentavosConverter>();

                e.HasOne(p => p.Producto)
                    .WithMany(p => p.Localizaciones)
                    .HasForeignKey(p => p.ProductoId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(p => p.Localizacion)
                    .WithMany(l => l.PreciosProductos)
                    .HasForeignKey(p => p.LocalizacionId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Un solo costo/precio por producto y localizacion.
                e.HasIndex(p => new { p.ProductoId, p.LocalizacionId }).IsUnique();
            });

            modelBuilder.Entity<DetalleVenta>(e =>
            {
                e.Property(d => d.PrecioUnitario).HasConversion<DineroCentavosConverter>();
                e.Property(d => d.SubTotal).HasConversion<DineroCentavosConverter>();

                e.HasOne(d => d.Venta)
                    .WithMany(v => v.Detalles)
                    .HasForeignKey(d => d.VentaId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(d => d.Producto)
                    .WithMany()
                    .HasForeignKey(d => d.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Venta>(e =>
            {
                e.Property(v => v.Total).HasConversion<DineroCentavosConverter>();

                e.HasOne(v => v.MetodoPago)
                    .WithMany()
                    .HasForeignKey(v => v.MetodoPagoId)
                    .OnDelete(DeleteBehavior.Restrict);

                // La localizacion es opcional para conservar las ventas anteriores.
                e.HasOne(v => v.Localizacion)
                    .WithMany()
                    .HasForeignKey(v => v.LocalizacionId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(v => v.Fecha);
                e.HasIndex(v => v.LocalizacionId);
            });

            modelBuilder.Entity<MovimientoInventario>(e =>
            {
                e.HasOne(m => m.Producto)
                    .WithMany()
                    .HasForeignKey(m => m.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Finanza>(e =>
            {
                e.Property(f => f.Monto).HasConversion<DineroCentavosConverter>();

                e.HasOne(f => f.CategoriaFinanza)
                    .WithMany()
                    .HasForeignKey(f => f.CategoriaFinanzaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(f => f.Fecha);
            });

            modelBuilder.Entity<MetodoPago>(e =>
            {
                e.Property(m => m.Nombre).IsRequired().HasMaxLength(60);
                e.HasIndex(m => m.Nombre).IsUnique();

                // Datos semilla editables. Efectivo es el predeterminado del negocio.
                e.HasData(
                    new MetodoPago { Id = 1, Nombre = "Efectivo", Activo = true, EsPredeterminado = true },
                    new MetodoPago { Id = 2, Nombre = "Tarjeta", Activo = true, EsPredeterminado = false },
                    new MetodoPago { Id = 3, Nombre = "Transferencia", Activo = true, EsPredeterminado = false });
            });

            modelBuilder.Entity<CategoriaFinanza>(e =>
            {
                e.Property(c => c.Nombre).IsRequired().HasMaxLength(80);
                e.HasIndex(c => new { c.Tipo, c.Nombre }).IsUnique();

                // Datos semilla editables: categorias de gasto y de ingreso extra.
                e.HasData(
                    new CategoriaFinanza { Id = 1, Nombre = "Insumos", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 2, Nombre = "Salarios", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 3, Nombre = "Alquiler", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 4, Nombre = "Servicios", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 5, Nombre = "Mantenimiento", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 6, Nombre = "Otros gastos", Tipo = TipoMovimiento.Gasto, Activo = true },
                    new CategoriaFinanza { Id = 7, Nombre = "Encargos", Tipo = TipoMovimiento.Ingreso, Activo = true },
                    new CategoriaFinanza { Id = 8, Nombre = "Ingresos extra", Tipo = TipoMovimiento.Ingreso, Activo = true },
                    new CategoriaFinanza { Id = 9, Nombre = "Otros ingresos", Tipo = TipoMovimiento.Ingreso, Activo = true });
            });

            modelBuilder.Entity<Empleado>(e =>
            {
                e.Property(x => x.Nombre).IsRequired().HasMaxLength(120);
                e.Property(x => x.Puesto).HasMaxLength(80);
                e.Property(x => x.Telefono).HasMaxLength(30);
                e.HasIndex(x => x.Activo);
            });

            modelBuilder.Entity<AsistenciaEmpleado>(e =>
            {
                e.Property(a => a.Notas).HasMaxLength(200);

                e.HasOne(a => a.Empleado)
                    .WithMany()
                    .HasForeignKey(a => a.EmpleadoId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Un empleado solo puede tener una asistencia por dia.
                e.HasIndex(a => new { a.EmpleadoId, a.Fecha }).IsUnique();
                e.HasIndex(a => a.Fecha);
            });

            modelBuilder.Entity<PagoEmpleado>(e =>
            {
                e.Property(p => p.Monto).HasConversion<DineroCentavosConverter>();
                e.Property(p => p.Descripcion).HasMaxLength(200);

                e.HasOne(p => p.Empleado)
                    .WithMany()
                    .HasForeignKey(p => p.EmpleadoId)
                    .OnDelete(DeleteBehavior.Restrict);

                // El gasto de finanzas es obligatorio: cada pago tiene su movimiento "Salarios".
                e.HasOne(p => p.Finanza)
                    .WithMany()
                    .HasForeignKey(p => p.FinanzaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(p => p.Fecha);
            });

            modelBuilder.Entity<Encargo>(e =>
            {
                e.Property(x => x.Cliente).IsRequired().HasMaxLength(120);
                e.Property(x => x.Telefono).HasMaxLength(30);
                e.Property(x => x.Descripcion).IsRequired().HasMaxLength(300);
                e.Property(x => x.Notas).HasMaxLength(300);
                e.Property(x => x.PrecioTotal).HasConversion<DineroCentavosConverter>();

                // El ingreso nace al entregar; es opcional (encargos sin cobro no generan finanza).
                e.HasOne(x => x.Finanza)
                    .WithMany()
                    .HasForeignKey(x => x.FinanzaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(x => x.Estado);
                e.HasIndex(x => x.FechaEntrega);
            });

            modelBuilder.Entity<ConfiguracionNegocio>(e =>
            {
                e.Property(c => c.NombreNegocio).IsRequired().HasMaxLength(120);
                e.Property(c => c.Moneda).IsRequired().HasMaxLength(10);

                e.HasData(new ConfiguracionNegocio
                {
                    Id = 1,
                    NombreNegocio = "Mi negocio",
                    Moneda = "$",
                    Logo = null,
                    RutaRespaldo = null
                });
            });
        }

        // Tablas de la base de datos
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Localizacion> Localizaciones { get; set; }
        public DbSet<ProductoLocalizacion> ProductosLocalizacion { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<DetalleVenta> DetallesVentas { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<Finanza> Finanzas { get; set; }
        public DbSet<MetodoPago> MetodosPago { get; set; }
        public DbSet<CategoriaFinanza> CategoriasFinanza { get; set; }
        public DbSet<ConfiguracionNegocio> ConfiguracionNegocio { get; set; }
        public DbSet<Empleado> Empleados { get; set; }
        public DbSet<AsistenciaEmpleado> AsistenciasEmpleados { get; set; }
        public DbSet<PagoEmpleado> PagosEmpleados { get; set; }
        public DbSet<Encargo> Encargos { get; set; }
    }
}
