using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class CompetitiesInDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Competities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naam = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AantalTeams = table.Column<int>(type: "int", nullable: false),
                    Modus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsGestart = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rondes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nummer = table.Column<int>(type: "int", nullable: false),
                    DuurMinuten = table.Column<int>(type: "int", nullable: false),
                    GestartOpUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompetitieId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rondes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rondes_Competities_CompetitieId",
                        column: x => x.CompetitieId,
                        principalTable: "Competities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naam = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResortType = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CompetitieId = table.Column<int>(type: "int", nullable: false),
                    StartprofielId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Teams_Competities_CompetitieId",
                        column: x => x.CompetitieId,
                        principalTable: "Competities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Teams_ResortStartprofielen_StartprofielId",
                        column: x => x.StartprofielId,
                        principalTable: "ResortStartprofielen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rondes_CompetitieId_Nummer",
                table: "Rondes",
                columns: new[] { "CompetitieId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_CompetitieId_ResortType",
                table: "Teams",
                columns: new[] { "CompetitieId", "ResortType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_StartprofielId",
                table: "Teams",
                column: "StartprofielId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Rondes");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "Competities");
        }
    }
}
