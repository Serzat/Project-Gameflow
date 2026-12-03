using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class BeslissingenPerTeam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TeamNummer",
                table: "beslissingen");

            migrationBuilder.AddColumn<string>(
                name: "ResortType",
                table: "beslissingen",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResortType",
                table: "beslissingen");

            migrationBuilder.AddColumn<int>(
                name: "TeamNummer",
                table: "beslissingen",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
