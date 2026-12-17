using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;

namespace GameflowTests;

public class SimulatieTests
{
    private static StartprofielResponse Profiel() => new("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);
    private static Beslissingen Keuzes(int ronde = 1) => new()
    {
        CompetitieId = 12, ResortType = "beach", RondeNummer = ronde, Kamerprijs = 45,
        MarketingBudget = 100, MarketingFocus = "Jong volwassenen", MarketingKanaal = "Instagram",
        AantalMedewerkers = 3, TypeInvestering = "Bar", DuurzaamheidMaatregel = "Slimme aansturing en verlichting",
        OnderhoudsNiveau = "Normaal", PersoneelTraining = "Basis"
    };
    [Fact]
    public void EersteRondeRekentAlleWaardenUit()
    {
        var p = Profiel();
        var stand = SimulatieBerekening.Bereken(p, SimulatieBerekening.Start(p, 12), Keuzes(), [], new Dictionary<string, decimal>());
        // Versie 2: vraag 40 + marketing 10 (4 + focus 3 + kanaal 3) + servicebonus 4 = 54 -> bezetting (40 + 54) / 2 = 47
        Assert.Equal(47, stand.Bezettingsgraad);
        Assert.Equal(3278m, stand.Omzet);      // 70,5 nachten x (€45 + €1,50 Bar)
        Assert.Equal(3240m, stand.Kosten);
        Assert.Equal(38m, stand.Winst);
        Assert.Equal(2538m, stand.Budget);
        Assert.Equal(55, stand.Gasttevredenheid);
        Assert.Equal(52, stand.Personeelstevredenheid);
        Assert.Equal(35, stand.Duurzaamheidsscore);
        Assert.Equal(2.7m, stand.Marktaandeel);
        Assert.Equal(42.2m, stand.Rondescore);
    }
    [Fact]
    public void HerhaaldeInvesteringKostNietsEnBlijftOmzetGeven()
    {
        var p = Profiel(); var eerste = Keuzes();
        var stand = SimulatieBerekening.Bereken(p, SimulatieBerekening.Start(p, 12), eerste, [], new Dictionary<string, decimal>());
        var tweede = SimulatieBerekening.Bereken(p, stand, Keuzes(2), [eerste], new Dictionary<string, decimal>());
        Assert.Equal(0m, SimulatieBerekening.InvesteringKosten("Bar", [eerste]));
        Assert.Equal(0m, SimulatieBerekening.MaatregelKosten(eerste.DuurzaamheidMaatregel, [eerste]));
        Assert.Equal(35, tweede.Duurzaamheidsscore);
        Assert.Equal(3557m, tweede.Omzet);
        Assert.Equal(707m, tweede.Winst);
    }
    [Fact]
    public void PersoneelBegrenstBezettingOokMetEvent()
    {
        var p = Profiel(); var b = Keuzes(); b.AantalMedewerkers = 1;
        var stand = SimulatieBerekening.Bereken(p, SimulatieBerekening.Start(p, 12), b, [], new Dictionary<string, decimal> { ["bezettingsgraad"] = 100 });
        Assert.Equal(60, stand.Bezettingsgraad);
    }
    [Fact]
    public void MarktaandeelVerliestGeenDecimalen()
    {
        var p = Profiel(); var vorige = SimulatieBerekening.Start(p, 12);
        var stand = SimulatieBerekening.Bereken(p, vorige, Keuzes(), [], new Dictionary<string, decimal> { ["bezettingsgraad"] = -1.5m });
        Assert.Equal(46, stand.Bezettingsgraad);
        Assert.Equal(2.6m, stand.Marktaandeel);
    }
    [Fact]
    public void MeerMarketingLevertSteedsMinderExtraOp()
    {
        // Versie 2: €0 / €100 / €300 / €600 geeft 0 / 4 / 8 / 12 vraagpunten (+6 bonus voor focus en kanaal vanaf €100)
        var p = Profiel();
        int Bezetting(decimal budget)
        {
            var b = Keuzes(); b.MarketingBudget = budget;
            return SimulatieBerekening.Bereken(p, SimulatieBerekening.Start(p, 12), b, [], new Dictionary<string, decimal>()).Bezettingsgraad;
        }
        Assert.Equal(42, Bezetting(0));
        Assert.Equal(47, Bezetting(100));
        Assert.Equal(49, Bezetting(300));
        Assert.Equal(51, Bezetting(600));
    }
    [Fact]
    public void ExtraPersoneelGeeftServicebonus()
    {
        // 5 kamers: minimum is 2 medewerkers. Elke medewerker daarboven +4 vraagpunten, maximaal +8.
        var p = Profiel();
        int Bezetting(int medewerkers)
        {
            var b = Keuzes(); b.AantalMedewerkers = medewerkers;
            return SimulatieBerekening.Bereken(p, SimulatieBerekening.Start(p, 12), b, [], new Dictionary<string, decimal>()).Bezettingsgraad;
        }
        Assert.Equal(45, Bezetting(2));
        Assert.Equal(47, Bezetting(3));
        Assert.Equal(49, Bezetting(6));   // bonus begrensd op +8
    }
    [Fact]
    public void OntslagKostPersoneelstevredenheid()
    {
        var p = Profiel();
        var vorige = SimulatieBerekening.Start(p, 12); vorige.AantalMedewerkers = 3;
        var b = Keuzes(); b.AantalMedewerkers = 2;
        var stand = SimulatieBerekening.Bereken(p, vorige, b, [], new Dictionary<string, decimal>());
        // 50 + 2 (basistraining) + 0 (werkdruk 2,5 kamer per medewerker) - 5 (één ontslag) = 47
        Assert.Equal(47, stand.Personeelstevredenheid);
    }
    [Fact]
    public void DoelenUitAlleLevelsTellenVoorTotaalscore()
    {
        Assert.Equal(58m, ScoreBerekening.Totaal(70, 5, 10));
        Assert.Equal(64m, ScoreBerekening.Totaal(70, 6, 10));
        Assert.Equal(100m, ScoreBerekening.Totaal(100, 10, 10));
    }
    [Fact]
    public void GeenBeslissingenGebruiktVeiligeStandaard()
    {
        var p = Profiel(); var b = SimulatieBerekening.Standaard(SimulatieBerekening.Start(p, 12), 1);
        Assert.Equal(45m, b.Kamerprijs);
        Assert.Equal(2, b.AantalMedewerkers);
        Assert.Equal(0m, SimulatieBerekening.VrijeUitgaven(b, [], 2));
    }
    [Fact]
    public void ExtraPersoneelTeltMeeInHetBudgetVanPeople()
    {
        // Marketing € 100 + training Basis € 50 + 1 extra medewerker (2 -> 3) x € 400 = € 550
        var b = Keuzes();
        Assert.Equal(400m, SimulatieBerekening.ExtraPersoneel(b, 2));
        Assert.Equal(550m, SimulatieBerekening.PeopleUitgaven(b, 2));
        // Evenveel medewerkers als vorige ronde: geen extra kosten
        Assert.Equal(150m, SimulatieBerekening.PeopleUitgaven(b, 3));
        // Ontslaan (5 -> 3) levert geen budget op
        Assert.Equal(150m, SimulatieBerekening.PeopleUitgaven(b, 5));
    }
}