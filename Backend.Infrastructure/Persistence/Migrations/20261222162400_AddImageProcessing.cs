using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddImageProcessing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "alto",
                table: "imagen",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ancho",
                table: "imagen",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "error_procesamiento",
                table: "imagen",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "estado",
                table: "imagen",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                // Images uploaded before this migration get their tiles on the next startup.
                defaultValue: "Processing");

            migrationBuilder.AddColumn<int>(
                name: "intentos_procesamiento",
                table: "imagen",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "archivo_por_borrar",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    url_archivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archivo_por_borrar", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_imagen_estado",
                table: "imagen",
                column: "estado");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "archivo_por_borrar");

            migrationBuilder.DropIndex(
                name: "IX_imagen_estado",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "alto",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "ancho",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "error_procesamiento",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "estado",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "intentos_procesamiento",
                table: "imagen");
        }
    }
}
