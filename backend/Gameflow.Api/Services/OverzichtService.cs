using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

public class OverzichtService(
    GameflowDb db,
    IStartprofielService startprofielService,
    IEventService eventService,
    IDoelService doelService) : IOverzichtService
{
    public async Task<OverzichtResponse?> GetOverzichtAsync(string resortType, string speler, CancellationToken ct)
    {
        // De startwaarden van dit resorttype (in de gekozen modus)
        var competitie = await Spelronde.VindCompetitieVoorTeamAsync(db, resortType, ct);
        var deelnemer = competitie is null ? null : await db.Teams
            .AsNoTracking()
            .Include(t => t.Startprofiel)
            .FirstOrDefaultAsync(t => t.CompetitieId == competitie.Id && t.ResortType == resortType, ct);
        var profiel = deelnemer?.Startwaarden;
        int competitieId = competitie?.Id ?? 0;
        profiel ??= await startprofielService.GetProfielAsync(resortType, ct);
        if (profiel is null)
        {
            return null;
        }

        // Alle standen van dit team in deze competitie, oudste eerst
        var standen = await db.TeamStanden
            .AsNoTracking()
            .Where(t => t.CompetitieId == competitieId && t.ResortType == resortType)
            .OrderBy(t => t.RondeNummer)
            .ToListAsync(ct);

        // De competitie bepaalt de ronde; gebruik geen cijfers uit een latere ronde.
        int ronde = await Spelronde.HuidigeRondeVoorTeamAsync(db, resortType, ct) ?? standen.LastOrDefault()?.RondeNummer ?? 1;
        var laatste = standen.LastOrDefault(t => t.RondeNummer <= ronde);

        // De cijfers van nu: de laatste stand, of de startwaarden in ronde 1
        var nu = laatste is null ? Cijfers.Van(profiel) : Cijfers.Van(laatste);

        // De cijfers van de vorige ronde, om de verandering te laten zien
        Cijfers? vorige = null;
        var standVorige = standen.FirstOrDefault(t => t.RondeNummer == (laatste?.RondeNummer ?? 0) - 1);
        if (laatste is not null)
        {
            vorige = standVorige is null ? Cijfers.Van(profiel) : Cijfers.Van(standVorige);
        }

        bool klein = competitie?.Modus == "standaard" && SimulatieBerekening.KleineStart(profiel);
        EnergieInfo? energie = null;
        int actief = nu.AantalKamers;
        if (competitie?.Modus == "standaard" && laatste is not null)
        {
            var keuzes = await db.beslissingen.AsNoTracking().Where(b => b.CompetitieId == competitieId &&
                b.ResortType == resortType && b.RondeNummer <= laatste.RondeNummer).ToListAsync(ct);
            var finance = keuzes.Where(b => OnderdeelStatus.TeltMee(b.FinanceStatus)).ToList();
            var keuze = finance.FirstOrDefault(b => b.RondeNummer == laatste.RondeNummer);
            string contract = SimulatieBerekening.Energiekeuze(keuze?.Energiecontract);
            decimal toeslag = klein && contract == "Groen" ? SimulatieBerekening.GroeneToeslag : SimulatieBerekening.Energie[contract].Kosten;
            int nieuw = keuze?.ExtraKamers ?? 0;
            actief -= nieuw;
            decimal basis = klein ? SimulatieBerekening.BasisEnergie(actief) : 150;
            decimal besparing = SimulatieBerekening.Besparing(finance.Select(b => b.DuurzaamheidMaatregel), klein ? actief : null);
            energie = new EnergieInfo(laatste.RondeNummer, contract, besparing, toeslag,
                basis - besparing + toeslag, contract == "Groen" ? 3 : -1, actief, nieuw);
        }

        VraagInfo? vraag = null;
        if (laatste is not null && laatste.GevraagdeNachten is int gevraagd && laatste.GeboekteNachten is int geboekt)
        {
            vraag = new VraagInfo(laatste.RondeNummer, gevraagd, geboekt, actief * SimulatieBerekening.NachtenPerRonde,
                (standVorige?.AantalMedewerkers ?? profiel.AantalMedewerkers) * SimulatieBerekening.NachtenPerMedewerker);
        }
        int vraagVoorPrijs = laatste?.GevraagdeNachten ?? (int)Math.Round(actief * 30m * nu.Bezettingsgraad / 100m, MidpointRounding.AwayFromZero);
        var team = new TeamInfo(
            speler, resortType, profiel.Locatie,
            nu.Budget, nu.AantalKamers, nu.AantalMedewerkers, profiel.Kamerprijs,
            competitie?.Modus == "standaard"
                ? SimulatieBerekening.Marktprijs(profiel.Kamerprijs, vraagVoorPrijs, klein)
                : null, klein);

        var kpis = new List<KpiResponse>
        {
            Kpi("bezettingsgraad", c => c.Bezettingsgraad),
            Kpi("kamerprijs", c => c.Kamerprijs),
            Kpi("winst", c => c.Winst),
            Kpi("gasttevredenheid", c => c.Gasttevredenheid),
            Kpi("personeelstevredenheid", c => c.Personeelstevredenheid),
            Kpi("duurzaamheidsscore", c => c.Duurzaamheidsscore),
            Kpi("marktaandeel", c => c.Marktaandeel),
            new KpiResponse("bezetteKamers", vraag is not null ? Math.Round(vraag.Geboekt / 30m, 1) : Math.Round(actief * nu.Bezettingsgraad / 100m),
                vorige is null ? null : standVorige?.GeboekteNachten is int eerder ? Math.Round(eerder / 30m, 1) : Math.Round((standen.FirstOrDefault(t => t.RondeNummer == laatste!.RondeNummer - 2)?.AantalKamers ??
                    profiel.AantalKamers) * vorige.Bezettingsgraad / 100m)),
        };

        var events = competitie is not null && competitie.IsGestart
            ? await eventService.GetEventsVoorTeamAsync(resortType, ronde, ct, competitie.Id)
            : new List<EventResponse>();

        // De doelen: welke zijn gehaald met de cijfers van nu, en op welk level zit het resort?
        var doelen = await doelService.GetDoelenAsync(resortType, ronde, nu.AlsWaarden(), ct, competitie?.Id ?? 0);

        return new OverzichtResponse(team, new RondeInfo(ronde, Spelopties.AantalRondes), kpis, events, doelen, energie, vraag);

        // Maakt een KPI-kaart met de waarde van nu en die van de vorige ronde
        KpiResponse Kpi(string key, Func<Cijfers, decimal> waarde) =>
            new(key, waarde(nu), vorige is null ? null : waarde(vorige));
    }

    // De cijfers van een team op één moment.
    // Zo kunnen startwaarden en teamstanden op dezelfde manier worden gebruikt.
    private record Cijfers(
        decimal Budget, int AantalKamers, int AantalMedewerkers, int Bezettingsgraad,
        decimal Kamerprijs, decimal Winst, int Gasttevredenheid, int Personeelstevredenheid,
        int Duurzaamheidsscore, decimal Marktaandeel)
    {
        public int BezetteKamers => (int)Math.Round(AantalKamers * Bezettingsgraad / 100m);

        // Alle cijfers met de kpi-namen uit Spelopties.Kpis (voor de doelen)
        public Dictionary<string, decimal> AlsWaarden() => new()
        {
            ["budget"] = Budget,
            ["aantalKamers"] = AantalKamers,
            ["aantalMedewerkers"] = AantalMedewerkers,
            ["bezettingsgraad"] = Bezettingsgraad,
            ["kamerprijs"] = Kamerprijs,
            ["winst"] = Winst,
            ["gasttevredenheid"] = Gasttevredenheid,
            ["personeelstevredenheid"] = Personeelstevredenheid,
            ["duurzaamheidsscore"] = Duurzaamheidsscore,
            ["marktaandeel"] = Marktaandeel,
        };

        public static Cijfers Van(StartprofielResponse p) => new(
            p.Startbudget, p.AantalKamers, p.AantalMedewerkers, p.Bezettingsgraad,
            p.Kamerprijs, 0, p.Gasttevredenheid, p.Personeelstevredenheid,
            p.Duurzaamheidsscore, p.Marktaandeel);

        public static Cijfers Van(TeamStand t) => new(
            t.Budget, t.AantalKamers, t.AantalMedewerkers, t.Bezettingsgraad,
            t.Kamerprijs, t.Winst, t.Gasttevredenheid, t.Personeelstevredenheid,
            t.Duurzaamheidsscore, t.Marktaandeel);
    }
}