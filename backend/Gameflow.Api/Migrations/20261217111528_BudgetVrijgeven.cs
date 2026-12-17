using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    /// <inheritdoc />
    public partial class BudgetVrijgeven : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BudgetVrijgegeven",
                table: "beslissingen",
                type: "bit",
                nullable: false,
                // Bestaande rijen: vrijgegeven, zodat een ronde die al loopt tijdens het updaten
                // niet ineens op slot gaat. Nieuwe rijen krijgen false vanuit de code.
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BudgetVrijgegeven",
                table: "beslissingen");
        }
    }
}
