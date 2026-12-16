using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class CompetitieIdInStanden : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TeamStanden_ResortType_RondeNummer",
                table: "TeamStanden");

            migrationBuilder.DropIndex(
                name: "IX_RondeTrekkingen_RondeNummer_Doel",
                table: "RondeTrekkingen");

            migrationBuilder.DropIndex(
                name: "IX_BehaaldeDoelen_ResortType_DoelId",
                table: "BehaaldeDoelen");

            migrationBuilder.AddColumn<int>(
                name: "CompetitieId",
                table: "TeamStanden",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CompetitieId",
                table: "RondeTrekkingen",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CompetitieId",
                table: "BehaaldeDoelen",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_TeamStanden_CompetitieId_ResortType_RondeNummer",
                table: "TeamStanden",
                columns: new[] { "CompetitieId", "ResortType", "RondeNummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RondeTrekkingen_CompetitieId_RondeNummer_Doel",
                table: "RondeTrekkingen",
                columns: new[] { "CompetitieId", "RondeNummer", "Doel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BehaaldeDoelen_CompetitieId_ResortType_DoelId",
                table: "BehaaldeDoelen",
                columns: new[] { "CompetitieId", "ResortType", "DoelId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TeamStanden_CompetitieId_ResortType_RondeNummer",
                table: "TeamStanden");

            migrationBuilder.DropIndex(
                name: "IX_RondeTrekkingen_CompetitieId_RondeNummer_Doel",
                table: "RondeTrekkingen");

            migrationBuilder.DropIndex(
                name: "IX_BehaaldeDoelen_CompetitieId_ResortType_DoelId",
                table: "BehaaldeDoelen");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "TeamStanden");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "RondeTrekkingen");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "BehaaldeDoelen");

            migrationBuilder.CreateIndex(
                name: "IX_TeamStanden_ResortType_RondeNummer",
                table: "TeamStanden",
                columns: new[] { "ResortType", "RondeNummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RondeTrekkingen_RondeNummer_Doel",
                table: "RondeTrekkingen",
                columns: new[] { "RondeNummer", "Doel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BehaaldeDoelen_ResortType_DoelId",
                table: "BehaaldeDoelen",
                columns: new[] { "ResortType", "DoelId" },
                unique: true);
        }
    }
}
