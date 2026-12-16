using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class ExtraBeslissingPerRol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BudgetVerdeling",
                table: "beslissingen",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "50/50"); // bestaande rijen: gelijke verdeling

            migrationBuilder.AddColumn<string>(
                name: "Energiecontract",
                table: "beslissingen",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gastenprogramma",
                table: "beslissingen",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BudgetVerdeling",
                table: "beslissingen");

            migrationBuilder.DropColumn(
                name: "Energiecontract",
                table: "beslissingen");

            migrationBuilder.DropColumn(
                name: "Gastenprogramma",
                table: "beslissingen");
        }
    }
}
