using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entregas.Api.Migraciones.Central
{
    /// <inheritdoc />
    public partial class Prospectos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Prospectos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Clave = table.Column<string>(type: "TEXT", nullable: false),
                    Empresa = table.Column<string>(type: "TEXT", nullable: false),
                    Segmento = table.Column<string>(type: "TEXT", nullable: true),
                    Zona = table.Column<string>(type: "TEXT", nullable: true),
                    Fuente = table.Column<string>(type: "TEXT", nullable: true),
                    Canal = table.Column<string>(type: "TEXT", nullable: true),
                    Contacto = table.Column<string>(type: "TEXT", nullable: true),
                    Calificacion = table.Column<int>(type: "INTEGER", nullable: true),
                    Motivo = table.Column<string>(type: "TEXT", nullable: true),
                    Estado = table.Column<string>(type: "TEXT", nullable: false),
                    UltimoContacto = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Seguimiento = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    ProximoPaso = table.Column<string>(type: "TEXT", nullable: true),
                    Asunto = table.Column<string>(type: "TEXT", nullable: true),
                    Mensaje = table.Column<string>(type: "TEXT", nullable: true),
                    Notas = table.Column<string>(type: "TEXT", nullable: true),
                    EmpresaId = table.Column<int>(type: "INTEGER", nullable: true),
                    ActualizadoEn = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EditadoEnGestion = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prospectos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Prospectos_Clave",
                table: "Prospectos",
                column: "Clave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prospectos_Estado",
                table: "Prospectos",
                column: "Estado");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Prospectos");
        }
    }
}
