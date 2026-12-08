using Gameflow.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Models;

// Hulpmethodes om de competitie en ronde van een team op te zoeken in de database.
public static class Spelronde
{
    // De nieuwste competitie waaraan het resorttype deelneemt (null als er geen is).
    public static async Task<Competitie?> VindCompetitieVoorTeamAsync(
        GameflowDb db, string resortType, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(resortType)) return null;

        return await db.Competities
            .Where(c => db.Teams.Any(t => t.CompetitieId == c.Id && t.ResortType == resortType))
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync(ct);
    }

    // De nieuwste competitie (die ziet de begeleider standaard).
    public static async Task<Competitie?> NieuwsteCompetitieAsync(GameflowDb db, CancellationToken ct = default)
    {
        return await db.Competities
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync(ct);
    }

    // De laatst gestarte ronde van het team. Nog niets gestart: ronde 1. Geen competitie: null.
    public static async Task<int?> HuidigeRondeVoorTeamAsync(
        GameflowDb db, string resortType, CancellationToken ct = default)
    {
        var competitie = await VindCompetitieVoorTeamAsync(db, resortType, ct);
        if (competitie is null) return null;

        var ronde = await db.Rondes
            .Where(r => r.CompetitieId == competitie.Id && r.GestartOpUtc != null)
            .OrderByDescending(r => r.Nummer)
            .FirstOrDefaultAsync(ct);

        return ronde?.Nummer ?? 1;
    }
}