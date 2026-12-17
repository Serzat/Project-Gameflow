using Gameflow.Api.Dtos;
using Gameflow.Api.Models;

namespace Gameflow.Api.Services;

// NIEUW: rekenmodel zonder database, zodat de berekening apart getest kan worden.
public static class SimulatieBerekening
{
    public static readonly Dictionary<string, (decimal Kosten, int Tevredenheid, decimal ExtraOmzet)> Investeringen = new()
    {
        // Versie 2 (KPI-rekenmodel): extra omzet per kamernacht gehalveerd
        ["Geen"] = (0, 0, 0), ["Bar"] = (300, 3, 1.5m), ["Gym"] = (400, 6, 1),
        ["Spa & Wellness"] = (800, 9, 2.5m), ["Casino"] = (1000, 4, 3)
    };
    public static readonly Dictionary<string, (decimal Kosten, int Effect, decimal Besparing)> Maatregelen = new()
    {
        ["Geen"] = (0, 0, 0), ["Slimme aansturing en verlichting"] = (150, 5, 15),
        ["Ventilatie en waterbesparing"] = (250, 8, 25), ["Isolatie"] = (400, 12, 40),
        ["Zonnepanelen installeren"] = (600, 15, 60)
    };
    public static readonly Dictionary<string, (decimal Kosten, int Effect)> Onderhoud = new()
    {
        ["Minimaal"] = (50, -4), ["Normaal"] = (100, 0), ["Maximaal"] = (200, 3)
    };
    public static readonly Dictionary<string, (decimal Kosten, int Effect)> Training = new()
    {
        ["Geen"] = (0, 0), ["Basis"] = (50, 2), ["Gemiddeld"] = (100, 4), ["Hoog"] = (200, 6)
    };
    // Versie 2: marketingbudget -> vraagpunten. Elke stap is duurder en levert minder extra op.
    public static readonly Dictionary<decimal, decimal> Marketing = new()
    {
        [0] = 0, [100] = 4, [300] = 8, [600] = 12
    };
    // Stap 5 teamrollen: één extra beslissing per rol. De eerste optie is neutraal (geen kosten,
    // geen effect), zodat een team dat niets kiest precies dezelfde uitkomst krijgt als vroeger.
    // Finance & Operations: energiecontract. Groen kost elke ronde geld en levert elke ronde duurzaamheid op.
    public static readonly Dictionary<string, (decimal Kosten, int Duurzaamheid)> Energie = new()
    {
        ["Grijs"] = (0, 0), ["Groen"] = (75, 3)
    };
    // People & Experience: gastenprogramma. Kost elke ronde geld en maakt gasten elke ronde iets blijer.
    // Bewust klein: gasttevredenheid telt op en verhoogt via (gast - 50) / 3 ook de vraag (zie BalansTests).
    public static readonly Dictionary<string, (decimal Kosten, int Gast)> Gastenprogrammas = new()
    {
        ["Geen"] = (0, 0), ["Welkomstpakket"] = (100, 1), ["Activiteitenprogramma"] = (250, 2)
    };
    // Resort manager: welk deel van het vrije budget mag Finance uitgeven (de rest is voor People)
    public static readonly Dictionary<string, decimal> Verdelingen = new()
    {
        ["70/30"] = 0.7m, ["50/50"] = 0.5m, ["30/70"] = 0.3m
    };
    public static string Energiekeuze(string? waarde) => string.IsNullOrEmpty(waarde) ? "Grijs" : waarde;
    // Loon per medewerker per ronde
    public const decimal Loon = 400;

    public static decimal[] Prijzen(StartprofielResponse p) => [p.Kamerprijs - 5, p.Kamerprijs, p.Kamerprijs + 5, p.Kamerprijs + 10];
    public static string Keuze(string? waarde) => string.IsNullOrEmpty(waarde) ? "Geen" : waarde;
    public static TeamStand Start(StartprofielResponse p, int competitieId) => new()
    {
        CompetitieId = competitieId, ResortType = p.ResortType, RondeNummer = 0, Budget = p.Startbudget,
        AantalKamers = p.AantalKamers, AantalMedewerkers = p.AantalMedewerkers, Bezettingsgraad = p.Bezettingsgraad,
        Kamerprijs = p.Kamerprijs, Gasttevredenheid = p.Gasttevredenheid, Personeelstevredenheid = p.Personeelstevredenheid,
        Duurzaamheidsscore = p.Duurzaamheidsscore, Marktaandeel = p.Marktaandeel
    };
    public static Beslissingen Standaard(TeamStand vorige, int ronde) => new()
    {
        CompetitieId = vorige.CompetitieId, ResortType = vorige.ResortType, RondeNummer = ronde,
        Kamerprijs = vorige.Kamerprijs, AantalMedewerkers = vorige.AantalMedewerkers, MarketingFocus = "Alle doelgroepen",
        TypeInvestering = "Geen", DuurzaamheidMaatregel = "Geen", OnderhoudsNiveau = "Minimaal"
    };
    // Teamrollen: stel de beslissingen samen die echt meetellen in de berekening.
    // Per onderdeel: Ingediend of Goedgekeurd -> de ingevulde keuzes,
    // Concept of Teruggestuurd -> de keuzes uit "standaard" (zie Standaard hierboven).
    // Bereken zelf verandert niet; die krijgt gewoon deze samengestelde rij.
    public static Beslissingen Samenstellen(Beslissingen rij, Beslissingen standaard)
    {
        var f = OnderdeelStatus.TeltMee(rij.FinanceStatus) ? rij : standaard;
        var p = OnderdeelStatus.TeltMee(rij.PeopleStatus) ? rij : standaard;

        return new Beslissingen
        {
            Id = rij.Id, CompetitieId = rij.CompetitieId, ResortType = rij.ResortType, RondeNummer = rij.RondeNummer,
            FinanceStatus = rij.FinanceStatus, PeopleStatus = rij.PeopleStatus,

            // Resort manager: de verdeling heeft geen status en telt altijd
            BudgetVerdeling = rij.BudgetVerdeling,

            // Finance & Operations
            Kamerprijs = f.Kamerprijs, Korting = f.Korting,
            TypeInvestering = f.TypeInvestering, InvesteringKosten = f.InvesteringKosten,
            DuurzaamheidMaatregel = f.DuurzaamheidMaatregel, DuurzaamheidKosten = f.DuurzaamheidKosten,
            OnderhoudsNiveau = f.OnderhoudsNiveau, Energiecontract = f.Energiecontract,

            // People & Experience
            AantalMedewerkers = p.AantalMedewerkers, PersoneelTraining = p.PersoneelTraining,
            MarketingBudget = p.MarketingBudget, MarketingFocus = p.MarketingFocus,
            MarketingKanaal = p.MarketingKanaal, DoelGroep = p.DoelGroep, Gastenprogramma = p.Gastenprogramma
        };
    }

    // De beslissingen van eerdere rondes, samengesteld zoals ze toen meetelden.
    // Uit de historie gebruikt het rekenmodel alleen de investering en de duurzaamheidsmaatregel
    // ("al gebouwd" = geen kosten meer). Die zijn in de standaardkeuzes altijd "Geen",
    // dus daarvoor maakt het niet uit welke vorige stand we aan Standaard meegeven.
    public static List<Beslissingen> HistorieSamenstellen(IEnumerable<Beslissingen> historie, TeamStand vorige) =>
        historie.Select(h => Samenstellen(h, Standaard(vorige, h.RondeNummer))).ToList();

    public static decimal InvesteringKosten(string keuze, IEnumerable<Beslissingen> historie) =>
        historie.Any(b => b.TypeInvestering == keuze) ? 0 : Investeringen[keuze].Kosten;
    public static decimal MaatregelKosten(string keuze, IEnumerable<Beslissingen> historie) =>
        historie.Any(b => b.DuurzaamheidMaatregel == keuze) ? 0 : Maatregelen[keuze].Kosten;
    // Wat een team bovenop de vaste kosten uitgeeft, gesplitst per onderdeel
    // (minimaal onderhoud, € 50, telt niet als vrije uitgave).
    public static decimal FinanceUitgaven(Beslissingen b, IEnumerable<Beslissingen> historie) =>
        InvesteringKosten(b.TypeInvestering, historie) + MaatregelKosten(b.DuurzaamheidMaatregel, historie) +
        Onderhoud[b.OnderhoudsNiveau].Kosten - 50 + Energie[Energiekeuze(b.Energiecontract)].Kosten;
    // People betaalt ook het loon van elke medewerker die er deze ronde bij komt. Het loon van het
    // bestaande personeel (en kamers, nachten, energie) zijn lopende kosten: die worden uit de omzet
    // van de ronde betaald, net als vroeger. Ontslaan levert geen budget op (dat kost al personeelstevredenheid).
    public static decimal ExtraPersoneel(Beslissingen b, int vorigeMedewerkers) =>
        Loon * Math.Max(0, b.AantalMedewerkers - vorigeMedewerkers);
    public static decimal PeopleUitgaven(Beslissingen b, int vorigeMedewerkers) =>
        b.MarketingBudget + Training[Keuze(b.PersoneelTraining)].Kosten + Gastenprogrammas[Keuze(b.Gastenprogramma)].Kosten +
        ExtraPersoneel(b, vorigeMedewerkers);
    public static decimal VrijeUitgaven(Beslissingen b, IEnumerable<Beslissingen> historie, int vorigeMedewerkers) =>
        FinanceUitgaven(b, historie) + PeopleUitgaven(b, vorigeMedewerkers);

    public static TeamStand Bereken(StartprofielResponse p, TeamStand vorige, Beslissingen b,
        List<Beslissingen> historie, IReadOnlyDictionary<string, decimal> events)
    {
        decimal E(string kpi) => events.GetValueOrDefault(kpi);
        int Rond(decimal x) => (int)Math.Round(x, 0, MidpointRounding.AwayFromZero);
        int Procent(decimal x) => Rond(Math.Clamp(x, 0, 100));
        int kamers = Math.Max(1, vorige.AantalKamers);
        int medewerkers = Math.Clamp(b.AantalMedewerkers, 1, 6);
        decimal marktprijs = Math.Max(1, p.Kamerprijs + E("kamerprijs"));
        decimal prijs = b.Kamerprijs * (1 - (b.Korting ?? 0) / 100m);
        // Marketingkanalen sluiten aan op de doelgroep; zonder marketingbudget geen bonus.
        string doelgroep = Keuze(b.DoelGroep);
        string kanaal = Keuze(b.MarketingKanaal);
        int kanaalbonus = kanaal switch
        {
            "Instagram" => b.MarketingFocus == "Jong volwassenen" ? 3 : 1,
            "Facebook" => b.MarketingFocus == "Ouderen" || doelgroep == "gezinnen" ? 3 : 1,
            "X" => doelgroep == "Particulieren" ? 3 : 1,
            "Threads" => doelgroep == "Studenten" ? 3 : 1,
            _ => 0
        };
        int focus = b.MarketingFocus == "Alle doelgroepen" ? 2 : 3;
        int doelgroepbonus = doelgroep == "Geen" ? 0 : 2;
        decimal marketing = Marketing.GetValueOrDefault(b.MarketingBudget) + (b.MarketingBudget > 0 ? focus + kanaalbonus + doelgroepbonus : 0);
        // Servicebonus: elke medewerker boven het minimum (kamers / 3, naar boven afgerond) geeft +4 vraagpunten, max +8.
        int nodig = (kamers + 2) / 3;
        decimal service = Math.Min(8, 4 * Math.Max(0, medewerkers - nodig));
        // Stap 5: extra beslissing van Finance (energie) en People (gastenprogramma); neutraal = 0
        var energie = Energie[Energiekeuze(b.Energiecontract)];
        var gasten = Gastenprogrammas[Keuze(b.Gastenprogramma)];
        decimal vraag = p.Bezettingsgraad - 30 * (prijs - marktprijs) / marktprijs + marketing + service + (vorige.Gasttevredenheid - 50) / 3m;
        // Maximaal de capaciteit die het personeel kan bedienen; ook bij negatieve events.
        decimal capaciteit = Math.Min(100, medewerkers * 3m / kamers * 100);
        int bezetting = Math.Min((int)Math.Floor(capaciteit), Procent(Math.Max(5, (vorige.Bezettingsgraad + vraag) / 2 + E("bezettingsgraad"))));
        // Een kamer-nacht is de rekeneenheid (geen unieke gast).
        decimal nachten = kamers * 30m * bezetting / 100;
        bool nieuweInvestering = b.TypeInvestering != "Geen" && !historie.Any(h => h.TypeInvestering == b.TypeInvestering);
        bool nieuweMaatregel = b.DuurzaamheidMaatregel != "Geen" && !historie.Any(h => h.DuurzaamheidMaatregel == b.DuurzaamheidMaatregel);
        var gebouwd = historie.Select(h => h.TypeInvestering).Append(b.TypeInvestering).Distinct().Where(Investeringen.ContainsKey).ToList();
        var duurzaam = historie.Select(h => h.DuurzaamheidMaatregel).Append(b.DuurzaamheidMaatregel).Distinct().Where(Maatregelen.ContainsKey).ToList();
        decimal omzet = Math.Round(nachten * (prijs + gebouwd.Sum(i => Investeringen[i].ExtraOmzet)), 0, MidpointRounding.AwayFromZero);
        decimal kosten = Math.Round(medewerkers * Loon + kamers * 100 + nachten * 10 + Math.Max(0, 150 - duurzaam.Sum(i => Maatregelen[i].Besparing)) +
            b.MarketingBudget + Onderhoud[b.OnderhoudsNiveau].Kosten + Training[Keuze(b.PersoneelTraining)].Kosten +
            InvesteringKosten(b.TypeInvestering, historie) + MaatregelKosten(b.DuurzaamheidMaatregel, historie) +
            energie.Kosten + gasten.Kosten, 0, MidpointRounding.AwayFromZero);
        decimal verhouding = kamers / (decimal)medewerkers;
        int bediening = verhouding <= 2 ? 2 : verhouding > 3 ? -4 : 0;
        int werkdruk = verhouding <= 1.5m ? 2 : verhouding > 2.5m ? -4 : 0;
        // Ontslag kost 5 punten personeelstevredenheid per ontslagen medewerker.
        int ontslag = 5 * Math.Max(0, vorige.AantalMedewerkers - medewerkers);
        var stand = new TeamStand
        {
            CompetitieId = vorige.CompetitieId, ResortType = vorige.ResortType, RondeNummer = b.RondeNummer,
            AantalKamers = kamers, AantalMedewerkers = medewerkers, Kamerprijs = b.Kamerprijs, Bezettingsgraad = bezetting,
            Omzet = omzet, Kosten = kosten, Winst = omzet - kosten,
            Budget = Math.Round(vorige.Budget + omzet - kosten + E("budget"), 0, MidpointRounding.AwayFromZero),
            Gasttevredenheid = Procent(vorige.Gasttevredenheid + Onderhoud[b.OnderhoudsNiveau].Effect + bediening +
                (nieuweInvestering ? Investeringen[b.TypeInvestering].Tevredenheid : 0) + 0.1m * (marktprijs - prijs) - (bezetting > 95 ? 2 : 0) +
                gasten.Gast + E("gasttevredenheid")),
            Personeelstevredenheid = Procent(vorige.Personeelstevredenheid + Training[Keuze(b.PersoneelTraining)].Effect + werkdruk - ontslag + E("personeelstevredenheid")),
            Duurzaamheidsscore = Procent(vorige.Duurzaamheidsscore + (nieuweMaatregel ? Maatregelen[b.DuurzaamheidMaatregel].Effect : 0) +
                energie.Duurzaamheid + E("duurzaamheidsscore")),
            Marktaandeel = Math.Round(Math.Clamp(vorige.Marktaandeel + (bezetting - vorige.Bezettingsgraad) / 10m + E("marktaandeel"), 0, 100), 2)
        };
        stand.Rondescore = ScoreBerekening.Bereken(stand, p);
        return stand;
    }
    public static Dictionary<string, decimal> Waarden(TeamStand t) => new()
    {
        ["budget"] = t.Budget, ["aantalKamers"] = t.AantalKamers, ["aantalMedewerkers"] = t.AantalMedewerkers,
        ["bezettingsgraad"] = t.Bezettingsgraad, ["kamerprijs"] = t.Kamerprijs, ["winst"] = t.Winst,
        ["gasttevredenheid"] = t.Gasttevredenheid, ["personeelstevredenheid"] = t.Personeelstevredenheid,
        ["duurzaamheidsscore"] = t.Duurzaamheidsscore, ["marktaandeel"] = t.Marktaandeel
    };
}