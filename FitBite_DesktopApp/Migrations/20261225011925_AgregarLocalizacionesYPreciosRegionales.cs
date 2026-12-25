using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FitBite_DesktopApp.Migrations
{
    /// <inheritdoc />
    public partial class AgregarLocalizacionesYPreciosRegionales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocalizacionId",
                table: "Ventas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Localizaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Activa = table.Column<bool>(type: "INTEGER", nullable: false),
                    EsBase = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Localizaciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductosLocalizacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    LocalizacionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Costo = table.Column<long>(type: "INTEGER", nullable: false),
                    Precio = table.Column<long>(type: "INTEGER", nullable: false),
                    Disponible = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductosLocalizacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductosLocalizacion_Localizaciones_LocalizacionId",
                        column: x => x.LocalizacionId,
                        principalTable: "Localizaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductosLocalizacion_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Localizaciones",
                columns: new[] { "Id", "Activa", "EsBase", "Nombre" },
                values: new object[,]
                {
                    { 1, true, true, "Jinotepe" },
                    { 2, true, false, "Managua" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_LocalizacionId",
                table: "Ventas",
                column: "LocalizacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Localizaciones_Nombre",
                table: "Localizaciones",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductosLocalizacion_LocalizacionId",
                table: "ProductosLocalizacion",
                column: "LocalizacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductosLocalizacion_ProductoId_LocalizacionId",
                table: "ProductosLocalizacion",
                columns: new[] { "ProductoId", "LocalizacionId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Ventas_Localizaciones_LocalizacionId",
                table: "Ventas",
                column: "LocalizacionId",
                principalTable: "Localizaciones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Los productos y ventas que ya existian pertenecen a la localizacion base (Jinotepe)
            // y quedan disponibles con el mismo costo y precio en las demas localizaciones activas (Managua).
            migrationBuilder.Sql(
                "INSERT INTO \"ProductosLocalizacion\" (\"ProductoId\", \"LocalizacionId\", \"Costo\", \"Precio\", \"Disponible\") " +
                "SELECT p.\"Id\", l.\"Id\", p.\"CostoUnitario\", p.\"PrecioVenta\", 1 " +
                "FROM \"Productos\" p CROSS JOIN \"Localizaciones\" l WHERE l.\"Activa\" = 1;");

            migrationBuilder.Sql(
                "UPDATE \"Ventas\" SET \"LocalizacionId\" = 1 WHERE \"LocalizacionId\" IS NULL;");

            migrationBuilder.DropColumn(
                name: "CostoUnitario",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "PrecioVenta",
                table: "Productos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CostoUnitario",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "PrecioVenta",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            // Al volver atras se recupera el costo y el precio de la localizacion base.
            migrationBuilder.Sql(
                "UPDATE \"Productos\" SET " +
                "\"CostoUnitario\" = COALESCE((SELECT pl.\"Costo\" FROM \"ProductosLocalizacion\" pl " +
                "WHERE pl.\"ProductoId\" = \"Productos\".\"Id\" AND pl.\"LocalizacionId\" = 1), 0), " +
                "\"PrecioVenta\" = COALESCE((SELECT pl.\"Precio\" FROM \"ProductosLocalizacion\" pl " +
                "WHERE pl.\"ProductoId\" = \"Productos\".\"Id\" AND pl.\"LocalizacionId\" = 1), 0);");

            migrationBuilder.DropForeignKey(
                name: "FK_Ventas_Localizaciones_LocalizacionId",
                table: "Ventas");

            migrationBuilder.DropTable(
                name: "ProductosLocalizacion");

            migrationBuilder.DropTable(
                name: "Localizaciones");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_LocalizacionId",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "LocalizacionId",
                table: "Ventas");
        }
    }
}
