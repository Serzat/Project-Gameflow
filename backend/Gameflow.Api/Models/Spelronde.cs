using Gameflow.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Models;

// Hulpmethodes om de competitie en ronde van een team op te zoeken in de database.
public static class Spelronde
{
    // De nieuwste open competitie waaraan het resorttype deelneemt (null als er geen is).
    // Afgesloten competities tellen niet mee.
    public static async Task<Competitie?> VindCompetitieVoorTeamAsync(
        GameflowDb db, string resortType, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(resortType)) return null;

        return await db.Competities
            .Where(c => !c.IsAfgesloten)
            .Where(c => db.Teams.Any(t => t.CompetitieId == c.Id && t.ResortType == resortType))
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync(ct);
    }

    // De nieuwste open competitie (die ziet de begeleider standaard).
    public static async Task<Competitie?> NieuwsteCompetitieAsync(GameflowDb db, CancellationToken ct = default)
    {
        return await db.Competities
            .Where(c => !c.IsAfgesloten)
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

    // Loopt deze ronde op dit moment?
    public static bool LooptNu(Ronde ronde, DateTime nuUtc) =>
        ronde.GestartOpUtc is DateTime gestart && nuUtc < gestart.AddMinutes(ronde.DuurMinuten);

    // De begeleider stopt een lopende ronde: de duur wordt ingekort tot de minuten die al
    // voorbij zijn (naar beneden afgerond), zodat de ronde meteen als afgelopen telt.
    // De volgende ronde start NIET vanzelf: de spelers krijgen eerst hun feedback.
    // Geeft false als de ronde niet loopt.
    public static bool Stop(Ronde ronde, DateTime nuUtc)
    {
        if (!LooptNu(ronde, nuUtc)) return false;

        ronde.DuurMinuten = Math.Max(0, (int)Math.Floor((nuUtc - ronde.GestartOpUtc!.Value).TotalMinutes));
        return true;
    }
}