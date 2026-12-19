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
        var keuzes = new List<Beslissingen>();
        if (competitie.Modus == "standaard")
            keuzes = await db.beslissingen.AsNoTracking().Where(b => b.CompetitieId == competitie.Id &&
                b.RondeNummer <= ronde).ToListAsync(ct);
        var teams = new List<RanglijstTeam>();
        foreach (var team in deelnemers)
        {
            var p = team.Startwaarden ?? await startprofielService.GetProfielAsync(team.ResortType, ct);
            if (p is null) continue;
            var eigen = standen.Where(t => t.ResortType == team.ResortType).ToList();
            var nu = eigen.LastOrDefault() ?? SimulatieBerekening.Start(p, competitie.Id);
            var ids = doelen.Where(d => d.ResortType == (competitie.Modus == "standaard" ? "alle" : team.ResortType)).Select(d => d.Id).ToHashSet();
            int Aantal(int r) => behaald.Count(b => b.ResortType == team.ResortType && ids.Contains(b.DoelId) && b.RondeNummer <= r);
            decimal Gemiddelde(int r) => eigen.Where(t => t.RondeNummer <= r).Select(t => t.Rondescore).DefaultIfEmpty(0).Average();
            decimal Score(int r) => ScoreBerekening.Totaal(Gemiddelde(r), Aantal(r), ids.Count, competitie.Modus == "standaard");
            int aantal = 0;
            if (competitie.Modus == "standaard")
            {
                var actief = SimulatieService.ActieveHistorie(keuzes.Where(b => b.ResortType == team.ResortType).ToList(),
                    eigen, SimulatieBerekening.Start(p, competitie.Id));
                aantal = SimulatieBerekening.AantalAanpakken(actief);
            }
            bool buiten = competitie.Modus == "standaard" && ronde >= Spelopties.AantalRondes && (aantal < 3 || Score(ronde) <= 0);
            teams.Add(new RanglijstTeam(team.Naam, Score(ronde), nu.Bezettingsgraad, nu.Gasttevredenheid, nu.Duurzaamheidsscore,
                Score(ronde) - Score(ronde - 1), team.ResortType == eigenResort, Aantal(ronde), ids.Count,
                Math.Round(Gemiddelde(ronde), 1), team.ResortType, nu.Winst, buiten, aantal));
        }
        return new RanglijstResponse(ronde, Spelopties.AantalRondes, teams.OrderBy(t => t.BuitenKlassement).ThenByDescending(t => t.Score)
            .ThenByDescending(t => t.BehaaldeDoelen).ThenByDescending(t => t.GemiddeldeKpi).ThenBy(t => t.Naam).ToList(), competitie.Modus == "standaard");
    }
}
