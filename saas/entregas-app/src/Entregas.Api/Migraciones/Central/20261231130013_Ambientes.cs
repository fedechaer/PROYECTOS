using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entregas.Api.Migraciones.Central
{
    /// <inheritdoc />
    public partial class Ambientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Ambiente",
                table: "Empresas",
                type: "TEXT",
                nullable: false,
                // Las empresas que ya existían están trabajando de verdad: quedan en producción.
                defaultValue: "Produccion");

            migrationBuilder.AddColumn<DateOnly>(
                name: "PruebaHasta",
                table: "Empresas",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Ambiente",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "PruebaHasta",
                table: "Empresas");
        }
    }
}
