using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitBite_DesktopApp.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEncargos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Encargos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Cliente = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Telefono = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Descripcion = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    Cantidad = table.Column<double>(type: "REAL", nullable: false),
                    PrecioTotal = table.Column<long>(type: "INTEGER", nullable: false),
                    FechaPedido = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    FechaEntrega = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Notas = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Estado = table.Column<int>(type: "INTEGER", nullable: false),
                    FinanzaId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Encargos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Encargos_Finanzas_FinanzaId",
                        column: x => x.FinanzaId,
                        principalTable: "Finanzas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Encargos_Estado",
                table: "Encargos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Encargos_FechaEntrega",
                table: "Encargos",
                column: "FechaEntrega");

            migrationBuilder.CreateIndex(
                name: "IX_Encargos_FinanzaId",
                table: "Encargos",
                column: "FinanzaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Encargos");
        }
    }
}
