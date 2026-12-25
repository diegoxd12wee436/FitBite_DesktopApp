using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitBite_DesktopApp.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEmpleadosAsistenciasPagos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Empleados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Puesto = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    Telefono = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empleados", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AsistenciasEmpleados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EmpleadoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    HoraEntrada = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    HoraSalida = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    Notas = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsistenciasEmpleados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsistenciasEmpleados_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosEmpleados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EmpleadoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Monto = table.Column<long>(type: "INTEGER", nullable: false),
                    Descripcion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    FinanzaId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosEmpleados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagosEmpleados_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosEmpleados_Finanzas_FinanzaId",
                        column: x => x.FinanzaId,
                        principalTable: "Finanzas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsistenciasEmpleados_EmpleadoId_Fecha",
                table: "AsistenciasEmpleados",
                columns: new[] { "EmpleadoId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsistenciasEmpleados_Fecha",
                table: "AsistenciasEmpleados",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_Activo",
                table: "Empleados",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_PagosEmpleados_EmpleadoId",
                table: "PagosEmpleados",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosEmpleados_Fecha",
                table: "PagosEmpleados",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_PagosEmpleados_FinanzaId",
                table: "PagosEmpleados",
                column: "FinanzaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsistenciasEmpleados");

            migrationBuilder.DropTable(
                name: "PagosEmpleados");

            migrationBuilder.DropTable(
                name: "Empleados");
        }
    }
}
