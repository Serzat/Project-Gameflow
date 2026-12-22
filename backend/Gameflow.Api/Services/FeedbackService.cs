using System.Globalization;
using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

public class FeedbackService(GameflowDb db, IRanglijstService ranglijstService) : IFeedbackService
{
    private static readonly CultureInfo Nederlands = new("nl-NL");

    public async Task<FeedbackResponse?> GetFeedbackAsync(string resortType, CancellationToken ct)
    {
        var competitie = await Spelronde.VindCompetitieVoorTeamAsync(db, resortType, ct);
        if (competitie is null) return null;
        var team = await db.Teams.AsNoTracking().Include(t => t.Startprofiel).FirstOrDefaultAsync(t => t.CompetitieId == competitie.Id && t.ResortType == resortType, ct);
        var profiel = team?.Startwaarden;
        if (profiel is null)
        {
            return null;
        }

        // Alle standen van alle teams, oudste ronde eerst
        var standen = await db.TeamStanden
            .AsNoTracking()
            .Where(t => t.CompetitieId == competitie.Id)
            .OrderBy(t => t.RondeNummer)
            .ToListAsync(ct);

        // De laatst berekende ronde van dit resort
        var standNu = standen.LastOrDefault(t => t.ResortType == resortType);
        if (standNu is null)
        {
            return null;
        }

        int ronde = standNu.RondeNummer;

        // De vorige ronde. Bij ronde 1 vergelijken we met de startwaarden
        var standVorige = standen.FirstOrDefault(t => t.ResortType == resortType && t.RondeNummer == ronde - 1);
        var nu = Cijfers.Van(standNu);
        var vorige = standVorige is null ? Cijfers.Van(profiel) : Cijfers.Van(standVorige);

        var ranglijst = await ranglijstService.GetRanglijstAsync(resortType, ct);
        var eigen = ranglijst.Teams.First(t => t.ResortType == resortType);
        int positie = eigen.BuitenKlassement ? 0 : ranglijst.Teams.IndexOf(eigen) + 1;
        var keuze = await db.beslissingen.AsNoTracking().FirstOrDefaultAsync(b => b.CompetitieId == competitie.Id && b.ResortType == resortType && b.RondeNummer == ronde, ct);
        var beslissingen = new List<BeslissingEffect>();
        if (keuze is not null)
        {
            // Teamrollen: toon de keuzes zoals ze in de berekening hebben geteld
            // (een onderdeel dat niet was ingediend telde met de standaardkeuzes)
            var vorigeStand = standVorige ?? SimulatieBerekening.Start(profiel, competitie.Id);
            if (!OnderdeelStatus.TeltMee(keuze.FinanceStatus))
                beslissingen.Add(new("Finance & Operations", "Dit onderdeel was niet ingediend: de standaardkeuzes zijn gebruikt.", false));
            if (!OnderdeelStatus.TeltMee(keuze.PeopleStatus))
                beslissingen.Add(new("People & Experience", "Dit onderdeel was niet ingediend: de standaardkeuzes zijn gebruikt.", false));
            keuze = SimulatieBerekening.Samenstellen(keuze, SimulatieBerekening.Standaard(vorigeStand, ronde));

            if (keuze.ExtraKamers > 0)
                beslissingen.Add(new("Nieuwe kamers", $"€ {(SimulatieBerekening.KleineStart(profiel) ? SimulatieBerekening.Bouwkosten(vorigeStand.AantalKamers, keuze.ExtraKamers) : keuze.ExtraKamers * SimulatieBerekening.KamerKosten)} bouwkosten. Vanaf ronde {ronde + 1} zijn er {standNu.AantalKamers} kamers.", true));
            decimal nettoPrijs = keuze.Kamerprijs * (1 - (keuze.Korting ?? 0) / 100m);
            beslissingen.Add(new("Kamerprijs & marketing", $"€{nettoPrijs.ToString("0.00", Nederlands)} per nacht na korting, €{keuze.MarketingBudget:0} marketing, bezetting {nu.Bezetting}% (vorige {vorige.Bezetting}%).", nu.Bezetting >= vorige.Bezetting));
            int ploeg = vorigeStand.AantalMedewerkers;
            int verschil = standNu.AantalMedewerkers - ploeg;
            string personeel = competitie.Modus == "standaard"
                ? $"Deze ronde {ploeg} medewerkers (€ {ploeg * SimulatieBerekening.Salaris} loon)."
                : $"{keuze.AantalMedewerkers} medewerkers.";
            if (competitie.Modus == "standaard" && verschil != 0)
            {
                personeel += verschil > 0 ? $" Werving € {verschil * SimulatieBerekening.Wervingskosten}." :
                    $" Ontslag {5 * verschil} punten personeelstevredenheid.";
                personeel += $" Volgende ronde {standNu.AantalMedewerkers} medewerkers.";
            }
            beslissingen.Add(new("Personeel & training", $"{personeel} Tevredenheid {standNu.Personeelstevredenheid}/100.",
                standNu.Personeelstevredenheid >= vorigeStand.Personeelstevredenheid));
            beslissingen.Add(new("Investering & onderhoud", $"{keuze.TypeInvestering}, {keuze.OnderhoudsNiveau}; gasttevredenheid {nu.Gast}/100.", nu.Gast >= vorige.Gast));
            beslissingen.Add(new("Duurzaamheid", $"{keuze.DuurzaamheidMaatregel}; score {nu.Duurzaam}/100.", nu.Duurzaam >= vorige.Duurzaam));
        }
        else beslissingen.Add(new("Geen keuzes ingediend", "De standaardkeuzes zijn gebruikt: vorige prijs en personeel, geen extra uitgaven, minimaal onderhoud.", false));
        beslissingen.Add(new("Financieel resultaat", $"Omzet €{standNu.Omzet:0}, kosten €{standNu.Kosten:0}, winst €{standNu.Winst:0}.", standNu.Winst >= 0));

        var kpis = new List<KpiVerandering>
        {
            MaakKpi("Bezettingsgraad", $"{nu.Bezetting}%", nu.Bezetting - vorige.Bezetting, "%", nu.Bezetting),
            MaakKpi("Gasttevredenheid", $"{nu.Gast} / 100", nu.Gast - vorige.Gast, "", nu.Gast),
            MaakKpi("Winst & Cashflow", "€ " + nu.Winst.ToString("N0", Nederlands),
                nu.Winst - vorige.Winst, "euro", (int)Math.Clamp(100 * nu.Winst / Math.Max(1, 0.8m * profiel.Startbudget), 0, 100)), // winstnorm uit scoreberekening (80%)
            MaakKpi("Duurzaamheid", $"{nu.Duurzaam} / 100", nu.Duurzaam - vorige.Duurzaam, "", nu.Duurzaam),
        };

        var goed = new List<string>();
        var beter = new List<string>();
        var advies = new List<string>();
        if (competitie.Modus == "standaard")
        {
            if (eigen.BuitenKlassement)
                beter.Add("Buiten het eindklassement. Je hebt drie verschillende aanpakken en een positieve totaalscore nodig.");
            var start = SimulatieBerekening.Start(profiel, competitie.Id);
            var voor = standVorige ?? start;
            var eerder = await db.beslissingen.AsNoTracking().Where(b => b.CompetitieId == competitie.Id &&
                b.ResortType == resortType && b.RondeNummer < ronde).ToListAsync(ct);
            var historie = SimulatieService.ActieveHistorie(eerder, standen.Where(t => t.ResortType == resortType).ToList(), start);
            if (keuze is null || SimulatieBerekening.Passief(voor, keuze, historie))
            {
                beter.Add("Geen actieve keuzes. De vaste kosten liepen door. Je krijgt geen rondepunten of nieuwe doelen.");
                advies.Add("Dien een passende prijs, personeelswijziging of investering in. Alleen het standaardformulier indienen telt niet.");
            }
            else
            {
                int verlies = SimulatieBerekening.Vraagverlies(keuze, historie);
                if (verlies > 0)
                {
                    beter.Add($"Herhaalde aanpak. De vraag daalde met {verlies} punten. Nieuwe doelen tellen deze ronde niet mee.");
                    advies.Add("Bekijk de bezetting en pas je nettoprijs, teamgrootte, marketingbudget of gastenprogramma aan.");
                }
            }
        }

        string bezettingTip = "Investeer in marketing om meer gasten aan te trekken.";
        if (standNu.GevraagdeNachten is int vraag && standNu.GeboekteNachten is int geboekt)
        {
            int kamers = standVorige?.AantalKamers ?? profiel.AantalKamers;
            int mensen = standVorige?.AantalMedewerkers ?? profiel.AantalMedewerkers;
            beslissingen.Add(new("Kamervraag", $"{vraag} kamernachten gevraagd, {geboekt} geboekt en {vraag - geboekt} misgelopen.", geboekt == vraag));
            if (vraag > geboekt)
            {
                bezettingTip = kamers == mensen * 2 ? "Je kamers en personeel zaten beide vol." :
                    kamers > mensen * 2 ? "Je personeel kon de vraag niet aan. Controleer de personeelsplanning." :
                    "Je kamers waren vol. Bekijk of uitbreiding rendabel is.";
                VoegToe(advies, bezettingTip);
            }
        }

        // Per KPI kijken of hij omhoog of omlaag ging
        Vergelijk("De bezettingsgraad", nu.Bezetting, vorige.Bezetting, bezettingTip);
        Vergelijk("De gasttevredenheid", nu.Gast, vorige.Gast, "Verbeter de service of faciliteiten om gasten tevredener te maken.");
        Vergelijk("De winst", nu.Winst, vorige.Winst, "Kies een goedkopere investering om je cashflow te beschermen.");
        Vergelijk("De duurzaamheidsscore", nu.Duurzaam, vorige.Duurzaam, "Investeer in duurzame keuzes, zoals zonnepanelen.");

        // KPI's die nog laag zijn
        if (nu.Bezetting < 50) { VoegToe(beter, "De bezettingsgraad is nog laag."); VoegToe(advies, bezettingTip); }
        if (nu.Gast < 50) { VoegToe(beter, "De gasttevredenheid is nog laag."); VoegToe(advies, "Verbeter de service of faciliteiten om gasten tevredener te maken."); }
        if (nu.Winst < 0) { VoegToe(beter, "Het resort maakt verlies."); VoegToe(advies, "Kies een goedkopere investering om je cashflow te beschermen."); }
        if (nu.Duurzaam < 50) { VoegToe(beter, "De duurzaamheidsscore is nog laag."); VoegToe(advies, "Investeer in duurzame keuzes, zoals zonnepanelen."); }

        // Nooit een leeg blok op het scherm
        if (goed.Count == 0) goed.Add("Deze ronde zijn er nog geen duidelijke verbeteringen.");
        if (beter.Count == 0) beter.Add("Geen grote problemen deze ronde, goed bezig!");
        if (advies.Count == 0) advies.Add("Controleer je bezetting en budget voordat je opnieuw kiest.");

        return new FeedbackResponse(
            TeamNaam: team!.Naam,
            RondeNummer: ronde,
            AantalRondes: Spelopties.AantalRondes,
            RondeAfgerond: true,          // een stand bestaat pas als de ronde berekend is
            AfgerondOp: null,
            TotaalScore: eigen.Score,
            Positie: positie,
            AantalTeams: ranglijst.Teams.Count,
            PuntenDezeRonde: standNu.Rondescore,
            Kpis: kpis,
            WatGingGoed: goed,
            WatKanBeter: beter,
            Advies: advies,
            Beslissingen: beslissingen);

        void Vergelijk(string naam, decimal waardeNu, decimal waardeVorige, string tip)
        {
            if (waardeNu > waardeVorige) VoegToe(goed, naam + " is gestegen.");
            else if (waardeNu < waardeVorige) { VoegToe(beter, naam + " is gedaald."); VoegToe(advies, tip); }
        }
    }

    // Maakt van een getal een KPI-kaart, bijvoorbeeld verschil 5 wordt "+5%"
    private static KpiVerandering MaakKpi(string naam, string waarde, decimal verschil, string eenheid, int balk)
    {
        string teken = verschil >= 0 ? "+" : "-";
        decimal absoluut = Math.Abs(verschil);

        string tekst = eenheid == "euro"
            ? (absoluut >= 1000 ? $"{teken}€{Math.Round(absoluut / 1000)}k" : $"{teken}€{absoluut:0}")
            : $"{teken}{absoluut:0}{eenheid}";

        return new KpiVerandering(naam, waarde, tekst, verschil >= 0, Math.Clamp(balk, 0, 100));
    }

    // Zelfde zin niet twee keer toevoegen
    private static void VoegToe(List<string> lijst, string zin)
    {
        if (!lijst.Contains(zin)) lijst.Add(zin);
    }

    // De vier KPI's die het feedbackscherm laat zien
    private record Cijfers(int Bezetting, int Gast, decimal Winst, int Duurzaam)
    {
        public static Cijfers Van(TeamStand t) =>
            new(t.Bezettingsgraad, t.Gasttevredenheid, t.Winst, t.Duurzaamheidsscore);

        public static Cijfers Van(StartprofielResponse p) =>
            new(p.Bezettingsgraad, p.Gasttevredenheid, 0, p.Duurzaamheidsscore);
    }
}