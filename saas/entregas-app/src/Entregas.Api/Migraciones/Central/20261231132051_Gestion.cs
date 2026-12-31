using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entregas.Api.Migraciones.Central
{
    /// <inheritdoc />
    public partial class Gestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactoEmail",
                table: "Empresas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactoNombre",
                table: "Empresas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactoTelefono",
                table: "Empresas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EnProduccionDesde",
                table: "Empresas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Mensualidad",
                table: "Empresas",
                type: "TEXT",
                nullable: false,
                defaultValue: 100m);

            migrationBuilder.AddColumn<string>(
                name: "Moneda",
                table: "Empresas",
                type: "TEXT",
                nullable: false,
                defaultValue: "USD");

            migrationBuilder.AddColumn<string>(
                name: "NotasGestion",
                table: "Empresas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Mensajes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EmpresaId = table.Column<int>(type: "INTEGER", nullable: false),
                    De = table.Column<string>(type: "TEXT", nullable: false),
                    Texto = table.Column<string>(type: "TEXT", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Respuesta = table.Column<string>(type: "TEXT", nullable: true),
                    RespondidoEn = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Leido = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mensajes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Mensajes_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EmpresaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Monto = table.Column<decimal>(type: "TEXT", nullable: false),
                    Moneda = table.Column<string>(type: "TEXT", nullable: false),
                    Concepto = table.Column<string>(type: "TEXT", nullable: false),
                    Periodo = table.Column<string>(type: "TEXT", nullable: true),
                    Nota = table.Column<string>(type: "TEXT", nullable: true),
                    RegistradoEn = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pagos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pagos_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Mensajes_EmpresaId_Fecha",
                table: "Mensajes",
                columns: new[] { "EmpresaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_EmpresaId_Fecha",
                table: "Pagos",
                columns: new[] { "EmpresaId", "Fecha" });

            // Las que ya estaban en producción cuentan como clientes desde que se dieron de alta.
            migrationBuilder.Sql("UPDATE Empresas SET EnProduccionDesde = substr(CreadaEn, 1, 10) WHERE Ambiente = 'Produccion' AND EnProduccionDesde IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mensajes");

            migrationBuilder.DropTable(
                name: "Pagos");

            migrationBuilder.DropColumn(
                name: "ContactoEmail",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "ContactoNombre",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "ContactoTelefono",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "EnProduccionDesde",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "Mensualidad",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "Moneda",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "NotasGestion",
                table: "Empresas");
        }
    }
}
