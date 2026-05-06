using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BianchiLatina.Backend.Models;

namespace BianchiLatina.Backend.Data.Configurations
{
    public class VentaConfiguration : IEntityTypeConfiguration<Venta>
    {
        public void Configure(EntityTypeBuilder<Venta> builder)
        {
            builder.ToTable("Ventas");

            builder.HasKey(v => v.Id);

            builder.Property(v => v.TipoVenta)
                .IsRequired()
                .HasMaxLength(50); // "Efectivo" o "Cuotas"

            builder.Property(v => v.TotalVenta)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(v => v.NumeroCaja)
                .IsRequired()
                .HasDefaultValue(1);

            // 👇 ACÁ ESTÁ EL AGREGADO PARA EL INTERÉS
            builder.Property(v => v.InteresSemanal)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);
            // ------------------

            // Relación: Una Venta tiene un Cliente
            builder.HasOne(v => v.Cliente)
                .WithMany() // Un cliente puede tener muchas ventas
                .HasForeignKey(v => v.ClienteId)
                .OnDelete(DeleteBehavior.Restrict); // Si borro cliente, no borro ventas históricas (seguridad)

            builder.Property(v => v.Responsable)
                .IsRequired()
                .HasMaxLength(50);
        }
    }
}