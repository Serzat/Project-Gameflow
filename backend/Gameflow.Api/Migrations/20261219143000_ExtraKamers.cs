using Microsoft.EntityFrameworkCore.Migrations;

namespace Gameflow.Api.Migrations;

public partial class ExtraKamers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "ExtraKamers", table: "beslissingen",
            type: "int", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ExtraKamers", table: "beslissingen");
    }
}
