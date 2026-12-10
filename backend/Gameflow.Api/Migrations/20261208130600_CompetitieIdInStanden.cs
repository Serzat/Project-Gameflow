using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gameflow.Api.Migrations
{
    public partial class CompetitieIdInStanden : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NIEUW: De kolommen CompetitieId en de bijbehorende unieke indexen
            // zijn al aangemaakt door KpiRondeVerwerking in de samengevoegde migratiereeks.
            // Deze migratie blijft bestaan voor de migratiegeschiedenis.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // NIEUW: Niets terugdraaien; KpiRondeVerwerking beheert deze wijzigingen.
        }
    }
}
