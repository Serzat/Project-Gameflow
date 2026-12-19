using Microsoft.EntityFrameworkCore.Migrations;

namespace Gameflow.Api.Migrations;

public partial class Kamervraag : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "GevraagdeNachten", table: "TeamStanden", type: "int", nullable: true);
        migrationBuilder.AddColumn<int>(name: "GeboekteNachten", table: "TeamStanden", type: "int", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "GevraagdeNachten", table: "TeamStanden");
        migrationBuilder.DropColumn(name: "GeboekteNachten", table: "TeamStanden");
    }
}
