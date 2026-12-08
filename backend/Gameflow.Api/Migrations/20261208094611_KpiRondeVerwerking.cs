using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class KpiRondeVerwerking : Migration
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

            migrationBuilder.AlterColumn<decimal>(
                name: "Marktaandeel",
                table: "TeamStanden",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CompetitieId",
                table: "TeamStanden",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Kosten",
                table: "TeamStanden",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Omzet",
                table: "TeamStanden",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Rondescore",
                table: "TeamStanden",
                type: "decimal(5,1)",
                precision: 5,
                scale: 1,
                nullable: false,
                defaultValue: 0m);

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
                name: "Kosten",
                table: "TeamStanden");

            migrationBuilder.DropColumn(
                name: "Omzet",
                table: "TeamStanden");

            migrationBuilder.DropColumn(
                name: "Rondescore",
                table: "TeamStanden");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "RondeTrekkingen");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "BehaaldeDoelen");

            migrationBuilder.AlterColumn<int>(
                name: "Marktaandeel",
                table: "TeamStanden",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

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
