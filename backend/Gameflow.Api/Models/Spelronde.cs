using Gameflow.Api.Data;

namespace Gameflow.Api.Models;

public static class Spelronde
{
    // Voorlopig: de nieuwste competitie waaraan het resorttype deelneemt.
    // Later vervangen door een koppeling tussen speler en competitie in de database.
    public static Competitie? VindCompetitieVoorTeam(string resortType)
    {
        if (string.IsNullOrWhiteSpace(resortType)) return null;
        return SpelGegevens.Competities
            .Where(c => SpelGegevens.Teams.Any(t =>
                t.CompetitieId == c.Id && t.ResortType == resortType))
            .OrderByDescending(c => c.Id)
            .FirstOrDefault();
    }

    public static int? HuidigeRondeVoorTeam(string resortType)
    {
        var competitie = VindCompetitieVoorTeam(resortType);
        if (competitie is null) return null;
        return SpelGegevens.Rondes
            .Where(r => r.CompetitieId == competitie.Id && r.GestartOpUtc.HasValue)
            .OrderByDescending(r => r.Nummer)
            .FirstOrDefault()?.Nummer ?? 1;
    }
}
