using Microsoft.EntityFrameworkCore;
using BianchiLatina.Backend.Models;
using System.Reflection; // Necesario para Assembly

namespace BianchiLatina.Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Producto> Productos { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<DetalleVenta> DetallesVenta { get; set; }
        public DbSet<Cuota> Cuotas { get; set; }
        public DbSet<MovimientoCaja> MovimientosCaja { get; set; }
        public DbSet<CierreCaja> CierresCaja { get; set; }
        public DbSet<MovimientoLibreta> MovimientosLibreta { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ESTA LÍNEA ES MÁGICA:
            // Busca todas las clases "Configuration" en este proyecto y las aplica.
            // Así no tenés que agregar una línea por cada tabla nueva.
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}