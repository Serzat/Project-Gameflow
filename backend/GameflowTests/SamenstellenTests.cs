using Gameflow.Api.Models;
using Gameflow.Api.Services;

namespace GameflowTests;

// Stap 4 van de teamrollen: wat telt aan het einde van de ronde?
// Per onderdeel (Finance, People):
//   Goedgekeurd of Ingediend   -> de ingevulde keuzes
//   Concept of Teruggestuurd   -> de standaardkeuzes voor dat onderdeel
public class SamenstellenTests
{
    // Vorige stand: prijs 45, 2 medewerkers. Daaruit volgen de standaardkeuzes:
    // prijs 45, 2 medewerkers, marketing 0 / "Alle doelgroepen", geen investering,
    // geen maatregel, onderhoud "Minimaal", geen korting/training/kanaal/doelgroep.
    private static readonly TeamStand Vorige = new()
    {
        CompetitieId = 1, ResortType = "beach", RondeNummer = 1, Kamerprijs = 45, AantalMedewerkers = 2
    };

    private static Beslissingen Standaard => SimulatieBerekening.Standaard(Vorige, 2);

    // Een rij waarin beide rollen iets anders dan de standaard hebben ingevuld
    private static Beslissingen Ingevuld(string finance, string people) => new()
    {
        CompetitieId = 1, ResortType = "beach", RondeNummer = 2,
        FinanceStatus = finance, PeopleStatus = people,
        // Finance
        Kamerprijs = 55, Korting = 10, TypeInvestering = "Bar", DuurzaamheidMaatregel = "Isolatie", OnderhoudsNiveau = "Maximaal",
        // People
        AantalMedewerkers = 5, PersoneelTraining = "Hoog", MarketingBudget = 600, MarketingFocus = "Ouderen",
        MarketingKanaal = "Facebook", DoelGroep = "gezinnen"
    };

    [Theory]
    [InlineData(OnderdeelStatus.Goedgekeurd)]
    [InlineData(OnderdeelStatus.Ingediend)]
    public void IngediendOfGoedgekeurd_TeltDeIngevuldeKeuzes(string status)
    {
        var gebruikt = SimulatieBerekening.Samenstellen(Ingevuld(status, status), Standaard);

        Assert.Equal(55m, gebruikt.Kamerprijs);
        Assert.Equal(10, gebruikt.Korting);
        Assert.Equal("Bar", gebruikt.TypeInvestering);
        Assert.Equal("Maximaal", gebruikt.OnderhoudsNiveau);
        Assert.Equal(5, gebruikt.AantalMedewerkers);
        Assert.Equal(600m, gebruikt.MarketingBudget);
        Assert.Equal("Facebook", gebruikt.MarketingKanaal);
    }

    [Theory]
    [InlineData(OnderdeelStatus.Concept)]
    [InlineData(OnderdeelStatus.Teruggestuurd)]
    public void ConceptOfTeruggestuurd_TeltDeStandaardkeuzes(string status)
    {
        var gebruikt = SimulatieBerekening.Samenstellen(Ingevuld(status, status), Standaard);

        Assert.Equal(45m, gebruikt.Kamerprijs);
        Assert.Null(gebruikt.Korting);
        Assert.Equal("Geen", gebruikt.TypeInvestering);
        Assert.Equal("Minimaal", gebruikt.OnderhoudsNiveau);
        Assert.Equal(2, gebruikt.AantalMedewerkers);
        Assert.Equal(0m, gebruikt.MarketingBudget);
        Assert.Null(gebruikt.MarketingKanaal);
    }

    [Fact]
    public void AlleenHetOnderdeelDatNietOpTijdIs_VerliestZijnKeuzes()
    {
        // Finance is goedgekeurd, People is teruggestuurd en niet opnieuw ingediend
        var gebruikt = SimulatieBerekening.Samenstellen(
            Ingevuld(OnderdeelStatus.Goedgekeurd, OnderdeelStatus.Teruggestuurd), Standaard);

        // Finance telt
        Assert.Equal(55m, gebruikt.Kamerprijs);
        Assert.Equal("Bar", gebruikt.TypeInvestering);
        // People niet: standaardkeuzes
        Assert.Equal(2, gebruikt.AantalMedewerkers);
        Assert.Equal(0m, gebruikt.MarketingBudget);
        Assert.Equal("Alle doelgroepen", gebruikt.MarketingFocus);
        Assert.Null(gebruikt.PersoneelTraining);
    }

    [Fact]
    public void InvesteringDieNietMeetelde_GeldtLaterNietAlsGebouwd()
    {
        // Ronde 1: Finance koos een Bar, maar diende nooit in
        var ronde1 = Ingevuld(OnderdeelStatus.Concept, OnderdeelStatus.Ingediend);
        ronde1.RondeNummer = 1;

        var historie = SimulatieBerekening.HistorieSamenstellen([ronde1], Vorige);

        // Dus in ronde 2 kost een Bar gewoon weer € 300
        Assert.Equal("Geen", historie[0].TypeInvestering);
        Assert.Equal(300m, SimulatieBerekening.InvesteringKosten("Bar", historie));
    }

    [Fact]
    public void ExtraBeslissingen_VolgenHunOnderdeel_VerdelingTeltAltijd()
    {
        // Stap 5: energie hoort bij Finance, gastenprogramma bij People. De verdeling van de
        // manager heeft geen status en blijft dus altijd staan.
        var rij = Ingevuld(OnderdeelStatus.Ingediend, OnderdeelStatus.Concept);
        rij.Energiecontract = "Groen";
        rij.Gastenprogramma = "Activiteitenprogramma";
        rij.BudgetVerdeling = "70/30";

        var gebruikt = SimulatieBerekening.Samenstellen(rij, Standaard);

        Assert.Equal("Groen", gebruikt.Energiecontract);
        Assert.Null(gebruikt.Gastenprogramma);   // People telt niet: standaard = geen programma
        Assert.Equal("70/30", gebruikt.BudgetVerdeling);
    }
}
