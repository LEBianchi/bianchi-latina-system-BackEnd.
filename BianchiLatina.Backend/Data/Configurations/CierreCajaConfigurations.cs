using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BianchiLatina.Backend.Models;

namespace BianchiLatina.Backend.Data.Configurations
{
    public class CierreCajaConfiguration : IEntityTypeConfiguration<CierreCaja>
    {
        public void Configure(EntityTypeBuilder<CierreCaja> builder)
        {
            builder.ToTable("CierresCaja");
            builder.HasKey(c => c.Id);

            // Caja 1
            builder.Property(c => c.SistemaEfectivoCaja1).HasColumnType("decimal(18,2)");
            builder.Property(c => c.RealEfectivoCaja1).HasColumnType("decimal(18,2)");
            builder.Property(c => c.DiferenciaEfectivoCaja1).HasColumnType("decimal(18,2)");
            builder.Property(c => c.SistemaTransfCaja1).HasColumnType("decimal(18,2)");
            builder.Property(c => c.RealTransfCaja1).HasColumnType("decimal(18,2)");
            builder.Property(c => c.DiferenciaTransfCaja1).HasColumnType("decimal(18,2)");

            // Caja 2
            builder.Property(c => c.SistemaEfectivoCaja2).HasColumnType("decimal(18,2)");
            builder.Property(c => c.RealEfectivoCaja2).HasColumnType("decimal(18,2)");
            builder.Property(c => c.DiferenciaEfectivoCaja2).HasColumnType("decimal(18,2)");
            builder.Property(c => c.SistemaTransfCaja2).HasColumnType("decimal(18,2)");
            builder.Property(c => c.RealTransfCaja2).HasColumnType("decimal(18,2)");
            builder.Property(c => c.DiferenciaTransfCaja2).HasColumnType("decimal(18,2)");

            builder.Property(c => c.DiferenciaTotal).HasColumnType("decimal(18,2)");
            builder.Property(c => c.Responsable).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Observaciones).IsRequired(false);

            builder.HasMany(c => c.Movimientos)
                .WithOne()
                .HasForeignKey(m => m.CierreId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}