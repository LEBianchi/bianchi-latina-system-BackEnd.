using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BianchiLatina.Backend.Models;

namespace BianchiLatina.Backend.Data.Configurations
{
    public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
    {
        public void Configure(EntityTypeBuilder<Cliente> builder)
        {
            // Nombre de la tabla
            builder.ToTable("Clientes");

            // Clave Primaria
            builder.HasKey(c => c.Id);

            // Propiedades
            builder.Property(c => c.Nombre)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(c => c.Dni)
                .IsRequired()
                .HasMaxLength(20);

            // IMPORTANTE: Aseguramos que el DNI sea único en la base de datos
            builder.HasIndex(c => c.Dni)
                .IsUnique();

            builder.Property(c => c.Telefono)
                .HasMaxLength(50);

            builder.Property(c => c.Direccion)
                .HasMaxLength(250);

            // --- AGREGAR ESTO: CONFIGURACIÓN DE LOCALIDAD ---
            builder.Property(c => c.Localidad)
                .IsRequired()
                .HasMaxLength(100)
                .HasDefaultValue("Monteros"); // Valor por defecto si no se especifica
            // ------------------------------------------------

            // --- RELACIÓN CON VENTAS ---
            // Un Cliente -> Muchas Ventas
            builder.HasMany(c => c.Ventas)
                .WithOne(v => v.Cliente)
                .HasForeignKey(v => v.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);
            // Restrict: Evita que borres un cliente si tiene ventas (protección extra a nivel BD)
        }
    }
}