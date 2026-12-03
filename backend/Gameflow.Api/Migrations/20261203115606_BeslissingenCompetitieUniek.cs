using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class BeslissingenCompetitieUniek : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ResortType",
                table: "beslissingen",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "CompetitieId",
                table: "beslissingen",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_beslissingen_CompetitieId_ResortType_RondeNummer",
                table: "beslissingen",
                columns: new[] { "CompetitieId", "ResortType", "RondeNummer" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_beslissingen_CompetitieId_ResortType_RondeNummer",
                table: "beslissingen");

            migrationBuilder.DropColumn(
                name: "CompetitieId",
                table: "beslissingen");

            migrationBuilder.AlterColumn<string>(
                name: "ResortType",
                table: "beslissingen",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
