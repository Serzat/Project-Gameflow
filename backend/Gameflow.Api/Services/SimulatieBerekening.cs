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
            Kamerprijs = f.Kamerprijs, Korting = f.Korting, ExtraKamers = f.ExtraKamers,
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
    // Voor kosten tellen alleen eerder ingediende investeringen mee.
    public static List<Beslissingen> HistorieSamenstellen(IEnumerable<Beslissingen> historie, TeamStand vorige) =>
        historie.Select(h => Samenstellen(h, Standaard(vorige, h.RondeNummer))).ToList();

    public static decimal InvesteringKosten(string keuze, IEnumerable<Beslissingen> historie) =>
        historie.Any(b => b.TypeInvestering == keuze) ? 0 : Investeringen[keuze].Kosten;
    // Oudere competities behouden hun eigen startprofiel en tarieven.
    public static bool KleineStart(StartprofielResponse p) => p.AantalKamers == 1 && p.Startbudget == 1000;
    public const decimal GroeneToeslag = 100;
    public static decimal BasisEnergie(int kamers) => 50 + 25 * (kamers - 1);
    public static decimal Bouwkosten(int kamers, int aantal)
    {
        decimal kosten = 0;
        for (int i = 0; i < aantal; i++) kosten += 300 + 100 * (kamers + i - 1);
        return kosten;
    }

    private static decimal BesparingPerKeuze(string keuze, int kamers) =>
        Math.Round(Maatregelen[keuze].Besparing * BasisEnergie(kamers) / 150m, MidpointRounding.AwayFromZero);

    public static decimal MaatregelKosten(string keuze, IEnumerable<Beslissingen> historie, bool standaard = false, int? kamers = null)
    {
        if (historie.Any(b => b.DuurzaamheidMaatregel == keuze)) return 0;
        var maatregel = Maatregelen[keuze];
        if (kamers.HasValue) return 6 * BesparingPerKeuze(keuze, kamers.Value);
        return standaard ? 6 * maatregel.Besparing : maatregel.Kosten;
    }
    // Wat een team bovenop de vaste kosten uitgeeft, gesplitst per onderdeel
    // (minimaal onderhoud, € 50, telt niet als vrije uitgave).
    public const int KamerKosten = 600;
    public const int KamerLimiet = 10;
    public static decimal Besparing(IEnumerable<string> maatregelen, int? kamers = null) =>
        kamers.HasValue ? Math.Min(BasisEnergie(kamers.Value), maatregelen.Distinct().Where(Maatregelen.ContainsKey)
            .Sum(m => BesparingPerKeuze(m, kamers.Value))) :
        Math.Min(150m, maatregelen.Distinct().Where(Maatregelen.ContainsKey).Sum(m => Maatregelen[m].Besparing));

    public static decimal FinanceUitgaven(Beslissingen b, IEnumerable<Beslissingen> historie, bool standaard = false, int? kamers = null)
    {
        if (standaard && kamers.HasValue)
        {
            int extra = b.OnderhoudsNiveau switch { "Maximaal" => 60, "Normaal" => 20, _ => 0 };
            return InvesteringKosten(b.TypeInvestering, historie) + MaatregelKosten(b.DuurzaamheidMaatregel, historie, true, kamers)
                + extra * kamers.Value + (b.Energiecontract == "Groen" ? GroeneToeslag : 0) + Bouwkosten(kamers.Value, b.ExtraKamers);
        }
        return InvesteringKosten(b.TypeInvestering, historie) + MaatregelKosten(b.DuurzaamheidMaatregel, historie, standaard) +
        (standaard ? b.OnderhoudsNiveau switch { "Maximaal" => 350m, "Normaal" => 150m, _ => 50m } :
            Onderhoud[b.OnderhoudsNiveau].Kosten) - 50 + Energie[Energiekeuze(b.Energiecontract)].Kosten +
        (standaard ? b.ExtraKamers * KamerKosten : 0);
    }

    public const int Wervingskosten = 150;
    public const int Salaris = 400;
    public static decimal PeopleUitgaven(Beslissingen b, bool standaard = false, int? huidigePloeg = null, bool klein = false)
    {
        if (!standaard) return b.MarketingBudget + Training[Keuze(b.PersoneelTraining)].Kosten +
            Gastenprogrammas[Keuze(b.Gastenprogramma)].Kosten;
        decimal training = b.PersoneelTraining switch { "Basis" => 100, "Gemiddeld" => 225, "Hoog" => 400, _ => 0 };
        if (klein) training = (huidigePloeg ?? b.AantalMedewerkers) *
            (b.PersoneelTraining switch { "Basis" => 40, "Gemiddeld" => 75, "Hoog" => 125, _ => 0 });
        decimal programma = b.Gastenprogramma switch { "Welkomstpakket" => 200, "Activiteitenprogramma" => 450, _ => 0 };
        int nieuw = Math.Max(0, b.AantalMedewerkers - (huidigePloeg ?? b.AantalMedewerkers));
        return b.MarketingBudget + training + programma + nieuw * Wervingskosten;
    }
    public static decimal VrijeUitgaven(Beslissingen b, IEnumerable<Beslissingen> historie) =>
        FinanceUitgaven(b, historie) + PeopleUitgaven(b);

    // De vraag wordt in kamernachten berekend, onafhankelijk van de capaciteit.
    // Uitbreiden verandert de markt niet. Alleen de beschikbare capaciteit verandert.
    public const int NachtenPerRonde = 30;
    public const int NachtenPerMedewerker = 2 * NachtenPerRonde;
    public static decimal Marktprijs(decimal startprijs, int vraagNachten, bool klein = false) =>
        klein ? startprijs + (vraagNachten < 30 ? -3 : vraagNachten >= 75 ? 4 : 0) :
        startprijs + (vraagNachten < 83 ? -3 : vraagNachten >= 105 ? 4 : 0);

    public static int Kamervraag(int vorigeVraag, decimal vraagpunten, decimal evenement) =>
        Math.Max(0, (int)Math.Round(0.8m * vorigeVraag + 0.2m * 60 + 1.25m * vraagpunten +
            1.5m * evenement, MidpointRounding.AwayFromZero));

    private static decimal Netto(Beslissingen b) => b.Kamerprijs * (1 - (b.Korting ?? 0) / 100m);

    // Zelfs het indienen van het ongewijzigde formulier is geen actieve keuze.
    public static bool Passief(TeamStand vorige, Beslissingen b, List<Beslissingen> historie) =>
        Netto(b) == vorige.Kamerprijs && b.AantalMedewerkers == vorige.AantalMedewerkers &&
        FinanceUitgaven(b, historie, true) + PeopleUitgaven(b, true, vorige.AantalMedewerkers) == 0;

    // Een andere kanaalnaam of een korting met dezelfde nettoprijs verandert de aanpak niet.
    private static bool ZelfdeAanpak(Beslissingen h, Beslissingen b) =>
        Math.Abs(Netto(h) - Netto(b)) <= 2m && h.AantalMedewerkers == b.AantalMedewerkers &&
        h.MarketingBudget == b.MarketingBudget && Keuze(h.Gastenprogramma) == Keuze(b.Gastenprogramma);

    public static int AantalAanpakken(IEnumerable<Beslissingen> actief)
    {
        var uniek = new List<Beslissingen>();
        foreach (var b in actief.OrderBy(b => b.RondeNummer))
            if (!uniek.Any(h => ZelfdeAanpak(h, b))) uniek.Add(b);
        return uniek.Count;
    }

    public static int Vraagverlies(Beslissingen b, List<Beslissingen> historie)
    {
        int eerder = historie.Count(h => h.RondeNummer < b.RondeNummer && ZelfdeAanpak(h, b));
        return 6 * Math.Clamp(eerder - 1, 0, 3);
    }

    public static TeamStand Bereken(StartprofielResponse p, TeamStand vorige, Beslissingen b,
        List<Beslissingen> historie, IReadOnlyDictionary<string, decimal> events, bool standaardModus = false)
    {
        decimal E(string kpi) => events.GetValueOrDefault(kpi);
        int Rond(decimal x) => (int)Math.Round(x, 0, MidpointRounding.AwayFromZero);
        int Procent(decimal x) => Rond(Math.Clamp(x, 0, 100));
        int kamers = Math.Max(1, vorige.AantalKamers);
        // De opgeslagen keuze is de eindstand. De ploeg van nu draait de huidige ronde.
        int volgendePloeg = Math.Clamp(b.AantalMedewerkers, 1, 6);
        int medewerkers = standaardModus ? vorige.AantalMedewerkers : volgendePloeg;
        decimal marktprijs = Math.Max(1, p.Kamerprijs + E("kamerprijs"));
        decimal prijs = Netto(b);
        bool klein = standaardModus && KleineStart(p);
        int? tariefKamers = klein ? kamers : null;
        bool passief = standaardModus && Passief(vorige, b, historie);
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
        // Stap 5: extra beslissing van Finance (energie) en People (gastenprogramma); neutraal = 0
        var energie = Energie[Energiekeuze(b.Energiecontract)];
        var gasten = Gastenprogrammas[Keuze(b.Gastenprogramma)];
        decimal prijseffect = 0.1m * (marktprijs - prijs);
        int bezetting;
        decimal nachten;
        int? gevraagd = null;
        decimal marktgroei;
        if (standaardModus)
        {
            // Alleen voor de start of een oude stand moeten we nachten afleiden.
            int uitbreiding = historie.FirstOrDefault(h => h.RondeNummer == b.RondeNummer - 1)?.ExtraKamers ?? 0;
            int vorigeBoekingen = vorige.GeboekteNachten ?? Rond((kamers - uitbreiding) * NachtenPerRonde * vorige.Bezettingsgraad / 100m);
            int vorigeVraag = vorige.GevraagdeNachten ?? vorigeBoekingen;
            marktprijs = Math.Max(1, Marktprijs(p.Kamerprijs, vorigeVraag, klein) + E("kamerprijs"));
            decimal verschil = prijs - marktprijs;
            decimal gevoeligheid = 1.6m - 0.01m * Math.Max(0, vorige.Gasttevredenheid - 50);
            decimal prijsvraag = verschil <= 0 ? Math.Min(7m, -1.3m * verschil) : -gevoeligheid * verschil;
            prijseffect = Math.Min(1m, -0.25m * verschil);
            int bonus = kanaalbonus == 3 ? 4 : b.MarketingFocus == "Alle doelgroepen" ? 2 : 0;
            decimal marketing = Marketing.GetValueOrDefault(b.MarketingBudget) + (b.MarketingBudget > 0 ? bonus : 0);
            if (klein && b.MarketingBudget == 50) marketing = 2 + Math.Min(2, bonus);
            decimal vraagpunten = prijsvraag + marketing + (vorige.Gasttevredenheid - (klein ? 35 : 50)) / 3m - Vraagverlies(b, historie);
            decimal invloed = E("bezettingsgraad");
            if (klein && kamers == 1) invloed *= 0.4m;
            int aanvragen = Kamervraag(vorigeVraag, vraagpunten, invloed);
            if (passief) aanvragen = Math.Min(klein ? (medewerkers == 1 ? 11 : 15) : (medewerkers == 1 ? 15 : 22), aanvragen);
            gevraagd = aanvragen;
            int kamergrens = kamers * NachtenPerRonde;
            int personeelsgrens = medewerkers * NachtenPerMedewerker;
            nachten = Math.Min(aanvragen, Math.Min(kamergrens, personeelsgrens));
            bezetting = Math.Min((int)Math.Floor(100m * personeelsgrens / kamergrens), Procent(nachten * 100 / kamergrens));
            marktgroei = (nachten - vorigeBoekingen) / 15m;
        }
        else
        {
            int focus = b.MarketingFocus == "Alle doelgroepen" ? 2 : 3;
            int doelgroepbonus = doelgroep == "Geen" ? 0 : 2;
            decimal marketing = Marketing.GetValueOrDefault(b.MarketingBudget) + (b.MarketingBudget > 0 ? focus + kanaalbonus + doelgroepbonus : 0);
            int nodig = (kamers + 2) / 3;
            decimal service = Math.Min(8, 4 * Math.Max(0, medewerkers - nodig));
            decimal vraag = p.Bezettingsgraad - 30 * (prijs - marktprijs) / marktprijs + marketing + service + (vorige.Gasttevredenheid - 50) / 3m;
            decimal capaciteit = Math.Min(100, medewerkers * 3m / kamers * 100);
            bezetting = Math.Min((int)Math.Floor(capaciteit), Procent(Math.Max(5, (vorige.Bezettingsgraad + vraag) / 2 + E("bezettingsgraad"))));
            nachten = kamers * 30m * bezetting / 100;
            marktgroei = (bezetting - vorige.Bezettingsgraad) / 10m;
        }
        bool nieuweInvestering = b.TypeInvestering != "Geen" && !historie.Any(h => h.TypeInvestering == b.TypeInvestering);
        bool nieuweMaatregel = b.DuurzaamheidMaatregel != "Geen" && !historie.Any(h => h.DuurzaamheidMaatregel == b.DuurzaamheidMaatregel);
        var gebouwd = historie.Select(h => h.TypeInvestering).Append(b.TypeInvestering).Distinct().Where(Investeringen.ContainsKey).ToList();
        var duurzaam = historie.Select(h => h.DuurzaamheidMaatregel).Append(b.DuurzaamheidMaatregel).Distinct().Where(Maatregelen.ContainsKey).ToList();
        decimal omzet = Math.Round(nachten * (prijs + gebouwd.Sum(i => Investeringen[i].ExtraOmzet)), 0, MidpointRounding.AwayFromZero);
        decimal kosten = Math.Round(medewerkers * Salaris + kamers * 100 + nachten * 10 + (klein ? BasisEnergie(kamers) : 150) - Besparing(duurzaam, tariefKamers) +
            50 + FinanceUitgaven(b, historie, standaardModus, tariefKamers) + PeopleUitgaven(b, standaardModus, medewerkers, klein), 0, MidpointRounding.AwayFromZero);
        decimal verhouding = kamers / (decimal)medewerkers;
        int bediening = verhouding <= 2 ? 2 : verhouding > 3 ? -4 : 0;
        int werkdruk = verhouding <= 1.5m ? 2 : verhouding > 2.5m ? -4 : 0;
        int onderhoudEffect = Onderhoud[b.OnderhoudsNiveau].Effect;
        int programmaEffect = gasten.Gast;
        int trainingEffect = Training[Keuze(b.PersoneelTraining)].Effect;
        int energieEffect = energie.Duurzaamheid;
        if (standaardModus)
        {
            // Alleen verkochte kamernachten geven werk. Lege kamers kosten wel geld.
            decimal belasting = nachten / (medewerkers * NachtenPerMedewerker);
            bediening = belasting > 0.9m ? -2 : belasting > 0.8m ? 0 : belasting > 0.6m ? 1 : 2;
            werkdruk = belasting > 0.9m ? -4 : belasting > 0.6m ? 0 : 1;
            int tevreden = vorige.Personeelstevredenheid;
            bediening += klein ? (tevreden >= 80 ? 3 : tevreden >= 65 ? 1 : tevreden >= 35 ? 0 : tevreden >= 30 ? -1 : -6) :
                tevreden >= 80 ? 3 : tevreden >= 65 ? 1 : tevreden >= 45 ? 0 : tevreden >= 30 ? -3 : -6;
            if (b.OnderhoudsNiveau == "Minimaal") onderhoudEffect = -5;
            programmaEffect *= 2;
            // Alleen de vorige ronde telt voor de herhaling van intensieve maatregelen.
            var laatst = historie.FirstOrDefault(h => h.RondeNummer == b.RondeNummer - 1);
            int gast = vorige.Gasttevredenheid;
            if (gast >= 75) programmaEffect /= 2;
            if (b.OnderhoudsNiveau == "Maximaal")
            {
                if (gast >= 85) onderhoudEffect = 0;
                else if (gast >= 75) onderhoudEffect = 1;
                else if (gast > 60 || laatst?.OnderhoudsNiveau == "Maximaal") onderhoudEffect = 2;
            }
            if (klein) trainingEffect = trainingEffect * 3 / 2;
            if (tevreden >= 80) trainingEffect = Math.Min(trainingEffect, 1);
            else if (tevreden > 60 || laatst?.PersoneelTraining == "Hoog")
                trainingEffect = Math.Min(trainingEffect, klein ? 6 : 4);
            if (Energiekeuze(b.Energiecontract) == "Grijs") energieEffect = -1;
        }
        // Ontslag kost 5 punten personeelstevredenheid per ontslagen medewerker.
        int ontslag = 5 * Math.Max(0, vorige.AantalMedewerkers - volgendePloeg);
        var stand = new TeamStand
        {
            CompetitieId = vorige.CompetitieId, ResortType = vorige.ResortType, RondeNummer = b.RondeNummer,
            AantalKamers = kamers + (standaardModus ? b.ExtraKamers : 0), AantalMedewerkers = volgendePloeg, Kamerprijs = b.Kamerprijs, Bezettingsgraad = bezetting,
            GevraagdeNachten = gevraagd, GeboekteNachten = standaardModus ? (int)nachten : null,
            Omzet = omzet, Kosten = kosten, Winst = omzet - kosten,
            Budget = Math.Round(vorige.Budget + omzet - kosten + (passief ? Math.Min(0, E("budget")) : E("budget")), 0, MidpointRounding.AwayFromZero),
            Gasttevredenheid = Procent(vorige.Gasttevredenheid + onderhoudEffect + bediening +
                (nieuweInvestering ? Investeringen[b.TypeInvestering].Tevredenheid : 0) + prijseffect - (!standaardModus && bezetting > 95 ? 2 : 0) +
                programmaEffect + E("gasttevredenheid")),
            Personeelstevredenheid = Procent(vorige.Personeelstevredenheid + trainingEffect + werkdruk - ontslag + E("personeelstevredenheid")),
            Duurzaamheidsscore = Procent(vorige.Duurzaamheidsscore + (nieuweMaatregel ? Maatregelen[b.DuurzaamheidMaatregel].Effect : 0) +
                energieEffect + E("duurzaamheidsscore")),
            Marktaandeel = Math.Round(Math.Clamp(vorige.Marktaandeel + marktgroei + E("marktaandeel"), 0, 100), 2)
        };
        stand.Rondescore = passief ? 0 : ScoreBerekening.Bereken(stand, p, standaardModus);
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