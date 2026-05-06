using BianchiLatina.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;



namespace BianchiLatina.Backend.Data.Configurations

{

    public class ProductoConfiguration : IEntityTypeConfiguration<Producto>

    {

        public void Configure(EntityTypeBuilder<Producto> builder)

        {

            builder.ToTable("Productos");



            builder.HasKey(p => p.Id);



            builder.Property(p => p.Nombre)

                .IsRequired()

                .HasMaxLength(100);



            builder.Property(p => p.Descripcion)

                .HasMaxLength(200);



            builder.Property(P => P.Categoria)

                .IsRequired()

                .HasMaxLength(200);



            builder.Property(p => p.PrecioCosto)

                .HasColumnType("decimal(18,2)");



            builder.Property(p => p.PrecioVenta)

                .HasColumnType("decimal(18,2)");



            builder.Property(p => p.StockActual)

                .IsRequired();



            builder.Property(p => p.Activo)

                .HasDefaultValue(true);

        }

    }

}

