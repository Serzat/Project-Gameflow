using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

public class RanglijstService(GameflowDb db, IStartprofielService startprofielService) : IRanglijstService
{
    public async Task<RanglijstResponse> GetRanglijstAsync(string? eigenResort, CancellationToken ct)
    {
        var competitie = eigenResort is null ? await Spelronde.NieuwsteCompetitieAsync(db, ct)
            : await Spelronde.VindCompetitieVoorTeamAsync(db, eigenResort, ct);
        if (competitie is null) return new RanglijstResponse(0, Spelopties.AantalRondes, []);
        var deelnemers = await db.Teams.AsNoTracking().Include(t => t.Startprofiel).Where(t => t.CompetitieId == competitie.Id).ToListAsync(ct);
        var standen = await db.TeamStanden.AsNoTracking().Where(t => t.CompetitieId == competitie.Id).OrderBy(t => t.RondeNummer).ToListAsync(ct);
        int ronde = standen.Count == 0 ? 0 : standen.Max(t => t.RondeNummer);
        var doelen = await db.Doelen.AsNoTracking().Where(d => d.Modus == competitie.Modus).ToListAsync(ct);
        var behaald = await db.BehaaldeDoelen.AsNoTracking().Where(b => b.CompetitieId == competitie.Id).ToListAsync(ct);
        var teams = new List<RanglijstTeam>();
        // Stand na de vorige ronde per team: score, doelen en gemiddelde (voor de pijltjes)
        var vorige = new Dictionary<string, (decimal Score, int Doelen, decimal Gemiddelde)>();
        foreach (var team in deelnemers)
        {
            var p = team.Startwaarden ?? await startprofielService.GetProfielAsync(team.ResortType, ct);
            if (p is null) continue;
            var eigen = standen.Where(t => t.ResortType == team.ResortType).ToList();
            var nu = eigen.LastOrDefault() ?? SimulatieBerekening.Start(p, competitie.Id);
            var ids = doelen.Where(d => d.ResortType == (competitie.Modus == "standaard" ? "alle" : team.ResortType)).Select(d => d.Id).ToHashSet();
            int Aantal(int r) => behaald.Count(b => b.ResortType == team.ResortType && ids.Contains(b.DoelId) && b.RondeNummer <= r);
            decimal Gemiddelde(int r) => eigen.Where(t => t.RondeNummer <= r).Select(t => t.Rondescore).DefaultIfEmpty(0).Average();
            decimal Score(int r) => ScoreBerekening.Totaal(Gemiddelde(r), Aantal(r), ids.Count);
            teams.Add(new RanglijstTeam(team.Naam, Score(ronde), nu.Bezettingsgraad, nu.Gasttevredenheid, nu.Duurzaamheidsscore,
                Score(ronde) - Score(ronde - 1), team.ResortType == eigenResort, Aantal(ronde), ids.Count,
                Math.Round(Gemiddelde(ronde), 1), team.ResortType, nu.Winst));
            vorige[team.ResortType] = (Score(ronde - 1), Aantal(ronde - 1), Math.Round(Gemiddelde(ronde - 1), 1));
        }

        // Vanaf ronde 2: op welke plek stond elk team na de vorige ronde? (zelfde volgorde-regels als hieronder)
        if (ronde >= 2)
        {
            var vorigeVolgorde = teams
                .OrderByDescending(t => vorige[t.ResortType].Score)
                .ThenByDescending(t => vorige[t.ResortType].Doelen)
                .ThenByDescending(t => vorige[t.ResortType].Gemiddelde)
                .ThenBy(t => t.Naam)
                .Select(t => t.ResortType)
                .ToList();
            teams = teams.Select(t => t with { VorigePlek = vorigeVolgorde.IndexOf(t.ResortType) + 1 }).ToList();
        }
        return new RanglijstResponse(ronde, Spelopties.AantalRondes, teams.OrderByDescending(t => t.Score)
            .ThenByDescending(t => t.BehaaldeDoelen).ThenByDescending(t => t.GemiddeldeKpi).ThenBy(t => t.Naam).ToList());
    }
}
