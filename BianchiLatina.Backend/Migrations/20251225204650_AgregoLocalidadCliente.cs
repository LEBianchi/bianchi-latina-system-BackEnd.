using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BianchiLatina.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AgregoLocalidadCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Localidad",
                table: "Clientes",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "Monteros");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Localidad",
                table: "Clientes");
        }
    }
}
