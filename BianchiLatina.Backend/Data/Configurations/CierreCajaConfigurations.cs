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

            // Efectivo
            builder.Property(c => c.SaldoSistemaEfectivo).HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(c => c.SaldoRealEfectivo).HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(c => c.DiferenciaEfectivo).HasColumnType("decimal(18,2)").IsRequired();

            // Transferencias
            builder.Property(c => c.SaldoSistemaTransferencia).HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(c => c.SaldoRealTransferencia).HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(c => c.DiferenciaTransferencia).HasColumnType("decimal(18,2)").IsRequired();

            builder.Property(c => c.DiferenciaTotal).HasColumnType("decimal(18,2)").IsRequired();

            builder.Property(c => c.Responsable).IsRequired().HasMaxLength(100);

            builder.HasMany(c => c.Movimientos)
                .WithOne()
                .HasForeignKey(m => m.CierreId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}