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
        Assert.Equal(46, stand.Bezettingsgraad);
        Assert.Equal(3312m, stand.Omzet);
        Assert.Equal(3225m, stand.Kosten);
        Assert.Equal(87m, stand.Winst);
        Assert.Equal(2587m, stand.Budget);
        Assert.Equal(55, stand.Gasttevredenheid);
        Assert.Equal(52, stand.Personeelstevredenheid);
        Assert.Equal(35, stand.Duurzaamheidsscore);
        Assert.Equal(2.6m, stand.Marktaandeel);
        Assert.Equal(45.4m, stand.Rondescore);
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
        Assert.Equal(3528m, tweede.Omzet);
        Assert.Equal(708m, tweede.Winst);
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
        Assert.Equal(44, stand.Bezettingsgraad);
        Assert.Equal(2.4m, stand.Marktaandeel);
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
        Assert.Equal(0m, SimulatieBerekening.VrijeUitgaven(b, []));
    }
}
