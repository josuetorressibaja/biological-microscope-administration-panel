using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMicroscopyFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "publicada",
                table: "lamina",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "tincion",
                table: "lamina",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "micras_por_pixel",
                table: "imagen",
                type: "numeric(10,5)",
                precision: 10,
                scale: 5,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "objetivo",
                table: "imagen",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_imagen_objetivo",
                table: "imagen",
                sql: "objetivo IN (4, 10, 40, 100)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_imagen_objetivo",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "publicada",
                table: "lamina");

            migrationBuilder.DropColumn(
                name: "tincion",
                table: "lamina");

            migrationBuilder.DropColumn(
                name: "micras_por_pixel",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "objetivo",
                table: "imagen");
        }
    }
}
