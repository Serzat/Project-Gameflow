using Microsoft.EntityFrameworkCore.Migrations;

namespace Gameflow.Api.Migrations;

public partial class KleineStart : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(name: "Marktaandeel", table: "ResortStartprofielen",
            type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, oldClrType: typeof(int), oldType: "int");
        // Bestaande teams behouden hun profiel via StartprofielId. De seeder maakt de nieuwe reeks.
        migrationBuilder.Sql("UPDATE ResortStartprofielen SET Modus = 'standaard-v6' WHERE Modus = 'standaard'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM Teams t JOIN ResortStartprofielen p ON p.Id = t.StartprofielId WHERE p.Modus = 'standaard') THROW 50001, 'Er zijn teams met het nieuwe profiel. Herstel eerst een back-up.', 1;");
        migrationBuilder.Sql("DELETE FROM ResortStartprofielen WHERE Modus = 'standaard'");
        migrationBuilder.Sql("UPDATE ResortStartprofielen SET Modus = 'standaard' WHERE Modus = 'standaard-v6'");
        migrationBuilder.AlterColumn<int>(name: "Marktaandeel", table: "ResortStartprofielen", type: "int",
            nullable: false, oldClrType: typeof(decimal), oldType: "decimal(5,2)", oldPrecision: 5, oldScale: 2);
    }
}
