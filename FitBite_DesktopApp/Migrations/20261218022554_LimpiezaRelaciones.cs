using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitBite_DesktopApp.Migrations
{
    /// <inheritdoc />
    public partial class LimpiezaRelaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DetallesVentas_Productos_ProductosId",
                table: "DetallesVentas");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_Productos_ProductosId",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_Productos_Categorias_CategoriaId",
                table: "Productos");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ProductosId",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_DetallesVentas_ProductosId",
                table: "DetallesVentas");

            migrationBuilder.DropColumn(
                name: "ProductosId",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "ProductosId",
                table: "DetallesVentas");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ProductoId",
                table: "MovimientosInventario",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesVentas_ProductoId",
                table: "DetallesVentas",
                column: "ProductoId");

            migrationBuilder.AddForeignKey(
                name: "FK_DetallesVentas_Productos_ProductoId",
                table: "DetallesVentas",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_Productos_ProductoId",
                table: "MovimientosInventario",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Productos_Categorias_CategoriaId",
                table: "Productos",
                column: "CategoriaId",
                principalTable: "Categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DetallesVentas_Productos_ProductoId",
                table: "DetallesVentas");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_Productos_ProductoId",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_Productos_Categorias_CategoriaId",
                table: "Productos");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ProductoId",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_DetallesVentas_ProductoId",
                table: "DetallesVentas");

            migrationBuilder.AddColumn<int>(
                name: "ProductosId",
                table: "MovimientosInventario",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductosId",
                table: "DetallesVentas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ProductosId",
                table: "MovimientosInventario",
                column: "ProductosId");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesVentas_ProductosId",
                table: "DetallesVentas",
                column: "ProductosId");

            migrationBuilder.AddForeignKey(
                name: "FK_DetallesVentas_Productos_ProductosId",
                table: "DetallesVentas",
                column: "ProductosId",
                principalTable: "Productos",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_Productos_ProductosId",
                table: "MovimientosInventario",
                column: "ProductosId",
                principalTable: "Productos",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Productos_Categorias_CategoriaId",
                table: "Productos",
                column: "CategoriaId",
                principalTable: "Categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
