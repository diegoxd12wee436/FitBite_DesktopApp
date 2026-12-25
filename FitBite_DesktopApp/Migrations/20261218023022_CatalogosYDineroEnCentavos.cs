using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FitBite_DesktopApp.Migrations
{
    /// <summary>
    /// Fase 2: metodos de pago, categorias de finanzas y configuracion pasan a ser tablas editables
    /// con datos semilla. El dinero pasa de double (unidades) a long (centavos).
    /// Los UPDATE convierten los datos que ya existieran antes de cambiar las columnas.
    /// </summary>
    public partial class CatalogosYDineroEnCentavos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Tablas nuevas: catalogos editables y configuracion del negocio
            migrationBuilder.CreateTable(
                name: "CategoriasFinanza",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasFinanza", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionNegocio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NombreNegocio = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Moneda = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Logo = table.Column<string>(type: "TEXT", nullable: true),
                    RutaRespaldo = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionNegocio", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    EsPredeterminado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetodosPago", x => x.Id);
                });

            // Semillas de CategoriasFinanza: 1..6 gastos, 7..9 ingresos extra.
            migrationBuilder.InsertData(
                table: "CategoriasFinanza",
                columns: new[] { "Id", "Activo", "Nombre", "Tipo" },
                values: new object[,]
                {
                    { 1, true, "Insumos", 0 },
                    { 2, true, "Salarios", 0 },
                    { 3, true, "Alquiler", 0 },
                    { 4, true, "Servicios", 0 },
                    { 5, true, "Mantenimiento", 0 },
                    { 6, true, "Otros gastos", 0 },
                    { 7, true, "Encargos", 1 },
                    { 8, true, "Ingresos extra", 1 },
                    { 9, true, "Otros ingresos", 1 }
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionNegocio",
                columns: new[] { "Id", "Logo", "Moneda", "NombreNegocio", "RutaRespaldo" },
                values: new object[] { 1, null, "$", "Mi negocio", null });

            // Efectivo (Id 1) es el metodo predeterminado del negocio.
            migrationBuilder.InsertData(
                table: "MetodosPago",
                columns: new[] { "Id", "Activo", "EsPredeterminado", "Nombre" },
                values: new object[,]
                {
                    { 1, true, true, "Efectivo" },
                    { 2, true, false, "Tarjeta" },
                    { 3, true, false, "Transferencia" }
                });

            // 2) Dinero: las columnas pasan a INTEGER (centavos) y se multiplican los valores por 100.
            migrationBuilder.AlterColumn<long>(
                name: "Total",
                table: "Ventas",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<long>(
                name: "PrecioVenta",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<long>(
                name: "CostoUnitario",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<long>(
                name: "Monto",
                table: "Finanzas",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<long>(
                name: "SubTotal",
                table: "DetallesVentas",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<long>(
                name: "PrecioUnitario",
                table: "DetallesVentas",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.Sql(@"
UPDATE Productos SET CostoUnitario = CAST(ROUND(CostoUnitario * 100) AS INTEGER),
                     PrecioVenta   = CAST(ROUND(PrecioVenta   * 100) AS INTEGER);
UPDATE DetallesVentas SET PrecioUnitario = CAST(ROUND(PrecioUnitario * 100) AS INTEGER),
                           SubTotal       = CAST(ROUND(SubTotal       * 100) AS INTEGER);
UPDATE Ventas   SET Total = CAST(ROUND(Total * 100) AS INTEGER);
UPDATE Finanzas SET Monto = CAST(ROUND(Monto * 100) AS INTEGER);");

            // 3) Productos.Nombre pasa a ser obligatorio y con largo maximo
            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Productos",
                type: "TEXT",
                maxLength: 120,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            // 4) Categorias: NombreCategoria -> Nombre, conservando los nombres que hubiera
            migrationBuilder.RenameColumn(
                name: "NombreCategoria",
                table: "Categorias",
                newName: "Nombre");

            migrationBuilder.Sql("UPDATE Categorias SET Nombre = 'Sin nombre' WHERE Nombre IS NULL OR TRIM(Nombre) = '';");

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Categorias",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            // Si la tabla esta vacia, creamos la categoria generica "General".
            migrationBuilder.Sql("INSERT INTO Categorias (Nombre, Activo) SELECT 'General', 1 WHERE NOT EXISTS (SELECT 1 FROM Categorias);");

            // 5) Ventas.MetodoPagoVenta (enum 0..3) -> MetodoPagoId (tabla, 1..3)
            migrationBuilder.RenameColumn(
                name: "MetodoPagoVenta",
                table: "Ventas",
                newName: "MetodoPagoId");

            migrationBuilder.Sql(@"
UPDATE Ventas SET MetodoPagoId = CASE MetodoPagoId
    WHEN 0 THEN 1   -- Efectivo
    WHEN 1 THEN 2   -- Tarjeta
    WHEN 2 THEN 3   -- Transferencia
    ELSE 1          -- Fiado (ya no existe) -> Efectivo
END;");

            // 6) Finanzas.CategoriaGasto (enum) -> CategoriaFinanzaId (tabla)
            migrationBuilder.AddColumn<int>(
                name: "CategoriaFinanzaId",
                table: "Finanzas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 8); // Ingresos extra por defecto

            migrationBuilder.Sql(@"
UPDATE Finanzas SET CategoriaFinanzaId = CASE CategoriaGasto
    WHEN 0 THEN 3   -- Alquiler
    WHEN 1 THEN 4   -- Servicios
    WHEN 2 THEN 2   -- SalarioTrabajadores -> Salarios
    WHEN 3 THEN 5   -- Mantenimiento
    WHEN 4 THEN 1   -- Insumos
    ELSE 6          -- Otros gastos
END
WHERE Tipo = 0;");

            migrationBuilder.DropColumn(
                name: "CategoriaGasto",
                table: "Finanzas");

            // 7) Indices para filtros y ordenamientos frecuentes
            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Fecha",
                table: "Ventas",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_MetodoPagoId",
                table: "Ventas",
                column: "MetodoPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_Productos_Activo",
                table: "Productos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Finanzas_CategoriaFinanzaId",
                table: "Finanzas",
                column: "CategoriaFinanzaId");

            migrationBuilder.CreateIndex(
                name: "IX_Finanzas_Fecha",
                table: "Finanzas",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nombre",
                table: "Categorias",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasFinanza_Tipo_Nombre",
                table: "CategoriasFinanza",
                columns: new[] { "Tipo", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_Nombre",
                table: "MetodosPago",
                column: "Nombre",
                unique: true);

            // 8) Llaves foraneas hacia las tablas nuevas
            migrationBuilder.AddForeignKey(
                name: "FK_Finanzas_CategoriasFinanza_CategoriaFinanzaId",
                table: "Finanzas",
                column: "CategoriaFinanzaId",
                principalTable: "CategoriasFinanza",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ventas_MetodosPago_MetodoPagoId",
                table: "Ventas",
                column: "MetodoPagoId",
                principalTable: "MetodosPago",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Finanzas_CategoriasFinanza_CategoriaFinanzaId",
                table: "Finanzas");

            migrationBuilder.DropForeignKey(
                name: "FK_Ventas_MetodosPago_MetodoPagoId",
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_Fecha",
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_MetodoPagoId",
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Productos_Activo",
                table: "Productos");

            migrationBuilder.DropIndex(
                name: "IX_Finanzas_CategoriaFinanzaId",
                table: "Finanzas");

            migrationBuilder.DropIndex(
                name: "IX_Finanzas_Fecha",
                table: "Finanzas");

            migrationBuilder.DropIndex(
                name: "IX_Categorias_Nombre",
                table: "Categorias");

            // Finanzas: volver al enum CategoriaGasto
            migrationBuilder.AddColumn<int>(
                name: "CategoriaGasto",
                table: "Finanzas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE Finanzas SET CategoriaGasto = CASE CategoriaFinanzaId
    WHEN 1 THEN 4   -- Insumos
    WHEN 2 THEN 2   -- Salarios -> SalarioTrabajadores
    WHEN 3 THEN 0   -- Alquiler
    WHEN 4 THEN 1   -- Servicios
    WHEN 5 THEN 3   -- Mantenimiento
    WHEN 6 THEN 5   -- Otros gastos -> Otros
    ELSE NULL
END;");

            migrationBuilder.DropColumn(
                name: "CategoriaFinanzaId",
                table: "Finanzas");

            // Ventas: volver al enum 0..2
            migrationBuilder.Sql(@"
UPDATE Ventas SET MetodoPagoId = CASE MetodoPagoId
    WHEN 1 THEN 0
    WHEN 2 THEN 1
    WHEN 3 THEN 2
    ELSE 0
END;");

            migrationBuilder.RenameColumn(
                name: "MetodoPagoId",
                table: "Ventas",
                newName: "MetodoPagoVenta");

            // Categorias: volver a NombreCategoria nullable
            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Categorias",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 80);

            migrationBuilder.RenameColumn(
                name: "Nombre",
                table: "Categorias",
                newName: "NombreCategoria");

            // Productos.Nombre vuelve a ser nullable
            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Productos",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 120);

            // Dinero: dividir entre 100 y volver a double (unidades)
            migrationBuilder.Sql(@"
UPDATE Productos SET CostoUnitario = CostoUnitario / 100.0, PrecioVenta = PrecioVenta / 100.0;
UPDATE DetallesVentas SET PrecioUnitario = PrecioUnitario / 100.0, SubTotal = SubTotal / 100.0;
UPDATE Ventas   SET Total = Total / 100.0;
UPDATE Finanzas SET Monto = Monto / 100.0;");

            migrationBuilder.AlterColumn<double>(
                name: "Total",
                table: "Ventas",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<double>(
                name: "PrecioVenta",
                table: "Productos",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<double>(
                name: "CostoUnitario",
                table: "Productos",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<double>(
                name: "Monto",
                table: "Finanzas",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<double>(
                name: "SubTotal",
                table: "DetallesVentas",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<double>(
                name: "PrecioUnitario",
                table: "DetallesVentas",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.DropTable(name: "CategoriasFinanza");
            migrationBuilder.DropTable(name: "ConfiguracionNegocio");
            migrationBuilder.DropTable(name: "MetodosPago");
        }
    }
}
