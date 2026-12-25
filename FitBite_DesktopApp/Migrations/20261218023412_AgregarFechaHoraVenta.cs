using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitBite_DesktopApp.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFechaHoraVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaHora",
                table: "Ventas",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Las ventas anteriores no tenian hora: usamos su fecha a medianoche.
            migrationBuilder.Sql("UPDATE Ventas SET FechaHora = Fecha || ' 00:00:00' WHERE FechaHora LIKE '0001-01-01%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaHora",
                table: "Ventas");
        }
    }
}
