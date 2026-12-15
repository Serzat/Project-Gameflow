using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Xunit.Abstractions;

namespace GameflowTests;

// Balanscontrole voor de extra beslissing per rol (stap 5 teamrollen).
// We spelen 8 rondes met een vaste, "gewone" speelstijl: één keer zonder de nieuwe keuze
// en één keer met. Regel: de keuze moet iets opleveren op de KPI waarvoor hij bedoeld is,
// maar mag de gemiddelde rondescore niet meer dan 3 punten omhoog of omlaag duwen.
// Zo is geen enkele keuze altijd de beste of altijd een slechte keuze.
//
// Uitkomst (beach, 8 rondes, geen events; basis: gemiddelde rondescore 61,84, eindbudget € 9.515):
//   Groen energiecontract (€ 75, +3 duurzaamheid per ronde):  62,55 (+0,71), duurzaamheid 35 -> 59, budget € 8.915
//   Welkomstpakket (€ 100, +1 gasttevredenheid per ronde):    62,29 (+0,45), gast 69 -> 77, budget € 9.153
//   Activiteitenprogramma (€ 250, +2 gast per ronde):         61,43 (-0,41), gast 69 -> 85, budget € 8.281
//   Groen + Activiteitenprogramma samen:                      62,20 (+0,36)
// Eerste poging was Welkomstpakket € 80 / +3 en Activiteiten € 200 / +5 / +2 vraag: dat gaf
// +3,95 en +7,05. Gasttevredenheid telt elke ronde op en verhoogt via (gast - 50) / 3 ook de
// vraag, dus het effect stapelt: het team hield er zelfs meer geld aan over. Daarom kleiner en duurder.
public class BalansTests(ITestOutputHelper uitvoer)
{
    private const decimal MaxVerschil = 3m;

    // Zelfde beach-profiel als in SimulatieTests
    private static StartprofielResponse Profiel() => new("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);

    // Gewone speelstijl: marktprijs, wat marketing, 3 medewerkers, Bar en slimme verlichting in ronde 1
    private static Beslissingen Keuzes(int ronde, string? energie, string? gastenprogramma) => new()
    {
        CompetitieId = 12, ResortType = "beach", RondeNummer = ronde, Kamerprijs = 45,
        MarketingBudget = 100, MarketingFocus = "Jong volwassenen", MarketingKanaal = "Instagram",
        AantalMedewerkers = 3, TypeInvestering = "Bar", DuurzaamheidMaatregel = "Slimme aansturing en verlichting",
        OnderhoudsNiveau = "Normaal", PersoneelTraining = "Basis",
        Energiecontract = energie, Gastenprogramma = gastenprogramma
    };

    // 8 rondes spelen zonder events; geeft de laatste stand en de gemiddelde rondescore
    private static (TeamStand laatste, decimal gemiddelde) Speel(string? energie = null, string? gastenprogramma = null)
    {
        var p = Profiel();
        var stand = SimulatieBerekening.Start(p, 12);
        var historie = new List<Beslissingen>();
        var scores = new List<decimal>();

        for (int ronde = 1; ronde <= 8; ronde++)
        {
            var b = Keuzes(ronde, energie, gastenprogramma);
            stand = SimulatieBerekening.Bereken(p, stand, b, historie, new Dictionary<string, decimal>());
            historie.Add(b);
            scores.Add(stand.Rondescore);
        }

        return (stand, scores.Average());
    }

    private void Toon(string naam, (TeamStand laatste, decimal gemiddelde) basis, (TeamStand laatste, decimal gemiddelde) met) =>
        uitvoer.WriteLine($"{naam}: gemiddelde rondescore {basis.gemiddelde:0.00} -> {met.gemiddelde:0.00} " +
            $"(verschil {met.gemiddelde - basis.gemiddelde:+0.00;-0.00}), budget {basis.laatste.Budget} -> {met.laatste.Budget}, " +
            $"gast {basis.laatste.Gasttevredenheid} -> {met.laatste.Gasttevredenheid}, " +
            $"duurzaamheid {basis.laatste.Duurzaamheidsscore} -> {met.laatste.Duurzaamheidsscore}");

    [Fact]
    public void ZonderNieuweKeuzes_RekentHetSpelPreciesZoalsVroeger()
    {
        // Leeg energiecontract en gastenprogramma = Grijs en Geen: precies dezelfde uitkomst
        var leeg = Speel();
        var neutraal = Speel("Grijs", "Geen");

        Assert.Equal(leeg.gemiddelde, neutraal.gemiddelde);
        Assert.Equal(leeg.laatste.Budget, neutraal.laatste.Budget);
    }

    [Fact]
    public void GroenEnergiecontract_GeeftDuurzaamheidMaarIsNietAltijdDeBesteKeuze()
    {
        var basis = Speel();
        var groen = Speel(energie: "Groen");
        Toon("Groen", basis, groen);

        Assert.True(groen.laatste.Duurzaamheidsscore > basis.laatste.Duurzaamheidsscore);
        Assert.True(groen.laatste.Budget < basis.laatste.Budget);
        Assert.InRange(groen.gemiddelde - basis.gemiddelde, -MaxVerschil, MaxVerschil);
    }

    [Theory]
    [InlineData("Welkomstpakket")]
    [InlineData("Activiteitenprogramma")]
    public void Gastenprogramma_GeeftGasttevredenheidMaarIsNietAltijdDeBesteKeuze(string programma)
    {
        var basis = Speel();
        var met = Speel(gastenprogramma: programma);
        Toon(programma, basis, met);

        Assert.True(met.laatste.Gasttevredenheid > basis.laatste.Gasttevredenheid);
        Assert.True(met.laatste.Budget < basis.laatste.Budget);
        Assert.InRange(met.gemiddelde - basis.gemiddelde, -MaxVerschil, MaxVerschil);
    }

    [Fact]
    public void AlleNieuweKeuzesSamen_BlijvenBinnenDeGrens()
    {
        var basis = Speel();
        var alles = Speel("Groen", "Activiteitenprogramma");
        Toon("Groen + Activiteitenprogramma", basis, alles);

        Assert.InRange(alles.gemiddelde - basis.gemiddelde, -MaxVerschil, MaxVerschil);
    }

    [Theory]
    [InlineData("70/30", 1400, 600)]
    [InlineData("50/50", 1000, 1000)]
    [InlineData("30/70", 600, 1400)]
    public void Budgetverdeling_VerdeeltHetVrijeBudget(string verdeling, decimal finance, decimal people)
    {
        // Rekenvoorbeeld bij € 2.000 vrij budget: Finance krijgt zijn deel, People de rest
        decimal financeDeel = Math.Round(2000 * SimulatieBerekening.Verdelingen[verdeling], 0, MidpointRounding.AwayFromZero);

        Assert.Equal(finance, financeDeel);
        Assert.Equal(people, 2000 - financeDeel);
    }
}
