using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "primera_vista",
                table: "imagen",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "traza",
                table: "imagen",
                type: "character varying(55)",
                maxLength: 55,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "uso_lamina",
                columns: table => new
                {
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    lamina_id = table.Column<int>(type: "integer", nullable: false),
                    evento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_uso_lamina", x => new { x.fecha, x.lamina_id, x.evento });
                    table.ForeignKey(
                        name: "FK_uso_lamina_lamina_lamina_id",
                        column: x => x.lamina_id,
                        principalTable: "lamina",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_uso_lamina_lamina_id",
                table: "uso_lamina",
                column: "lamina_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "uso_lamina");

            migrationBuilder.DropColumn(
                name: "primera_vista",
                table: "imagen");

            migrationBuilder.DropColumn(
                name: "traza",
                table: "imagen");
        }
    }
}
