using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BianchiLatina.Backend.Models;

namespace BianchiLatina.Backend.Data.Configurations
{
    public class CuotaConfiguration : IEntityTypeConfiguration<Cuota>
    {
        public void Configure(EntityTypeBuilder<Cuota> builder)
        {
            builder.ToTable("Cuotas");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.MontoCuota)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(c => c.MontoPagado)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(c => c.FechaVencimiento)
                .IsRequired();

            builder.Property(c => c.FechaPago)
                .IsRequired(false);

            builder.HasOne(c => c.Venta)
                .WithMany(v => v.Cuotas)
                .HasForeignKey(c => c.VentaId)
                .OnDelete(DeleteBehavior.Cascade);
        }

    }
}