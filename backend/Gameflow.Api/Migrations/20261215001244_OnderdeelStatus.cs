using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class OnderdeelStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bestaande rijen zijn met de oude pagina's ingediend: die tellen als Ingediend.
            // Nieuwe rijen krijgen in C# de status Concept (zie Beslissingen.cs).
            migrationBuilder.AddColumn<string>(
                name: "FinanceStatus",
                table: "beslissingen",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Ingediend");

            migrationBuilder.AddColumn<string>(
                name: "PeopleStatus",
                table: "beslissingen",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Ingediend");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinanceStatus",
                table: "beslissingen");

            migrationBuilder.DropColumn(
                name: "PeopleStatus",
                table: "beslissingen");
        }
    }
}
