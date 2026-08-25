using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APIGeneradoresLiverpool.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Subestaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Fotografia = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subestaciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Generadores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fotografia = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubestacionId = table.Column<int>(type: "int", nullable: false),
                    NombreSAP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Generadores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Generadores_Subestaciones_SubestacionId",
                        column: x => x.SubestacionId,
                        principalTable: "Subestaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DatosGeneradores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneradorId = table.Column<int>(type: "int", nullable: false),
                    NumArranques = table.Column<int>(type: "int", nullable: false),
                    Temperatura = table.Column<float>(type: "real", nullable: false),
                    VoltajeBateria = table.Column<float>(type: "real", nullable: false),
                    NivelCombustible = table.Column<float>(type: "real", nullable: false),
                    PresionAceite = table.Column<float>(type: "real", nullable: false),
                    Frequencia = table.Column<float>(type: "real", nullable: false),
                    VoltajeAV = table.Column<float>(type: "real", nullable: false),
                    VoltajeVC = table.Column<float>(type: "real", nullable: false),
                    VoltajeCA = table.Column<float>(type: "real", nullable: false),
                    CorrienteA = table.Column<float>(type: "real", nullable: false),
                    CorrienteB = table.Column<float>(type: "real", nullable: false),
                    CorrienteC = table.Column<float>(type: "real", nullable: false),
                    KW = table.Column<float>(type: "real", nullable: false),
                    KVA = table.Column<float>(type: "real", nullable: false),
                    FP = table.Column<float>(type: "real", nullable: false),
                    Velocidad = table.Column<float>(type: "real", nullable: false),
                    HoraFechaConsulta = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatosGeneradores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DatosGeneradores_Generadores_GeneradorId",
                        column: x => x.GeneradorId,
                        principalTable: "Generadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DatosGeneradores_GeneradorId",
                table: "DatosGeneradores",
                column: "GeneradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Generadores_SubestacionId",
                table: "Generadores",
                column: "SubestacionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatosGeneradores");

            migrationBuilder.DropTable(
                name: "Generadores");

            migrationBuilder.DropTable(
                name: "Subestaciones");
        }
    }
}
