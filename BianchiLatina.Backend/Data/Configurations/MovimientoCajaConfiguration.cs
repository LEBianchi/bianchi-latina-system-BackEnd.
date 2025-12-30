using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BianchiLatina.Backend.Models;

namespace BianchiLatina.Backend.Data.Configurations
{
    public class MovimientoCajaConfiguration : IEntityTypeConfiguration<MovimientoCaja>
    {
        public void Configure(EntityTypeBuilder<MovimientoCaja> builder)
        {
            builder.ToTable("MovimientosCaja");

            builder.HasKey(m => m.Id);

            builder.Property(m => m.Tipo)
                .IsRequired()
                .HasMaxLength(20); // "Ingreso" / "Egreso"

            builder.Property(m => m.Concepto)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(m => m.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(m => m.MedioPago)
                .HasMaxLength(50)
                .HasDefaultValue("Efectivo");

            builder.Property(m => m.Responsable)
                .IsRequired()
                .HasMaxLength (50);
        }
    }
}