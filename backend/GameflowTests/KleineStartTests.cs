using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;

namespace GameflowTests;

public class KleineStartTests
{
    private static readonly StartprofielResponse Profiel =
        new("beach", "Bali", 1000, 1, 1, 30, 45, 35, 35, 15, 0.5m);

    [Fact]
    public void NietsDoenKostGeldEnLevertGeenPuntenOp()
    {
        var start = SimulatieBerekening.Start(Profiel, 1);
        Assert.Equal(0m, ScoreBerekening.Bereken(start, Profiel, true));
        var b = SimulatieBerekening.Standaard(start, 1);
        var t = SimulatieBerekening.Bereken(Profiel, start, b, [], new Dictionary<string, decimal>(), true);
        Assert.Equal(11, t.GeboekteNachten);
        Assert.Equal(-215m, t.Winst);
        Assert.Equal(785m, t.Budget);
        Assert.Equal(0m, t.Rondescore);
    }

    [Fact]
    public void UitbreidingEnIsolatieInDeEersteTweeRondes()
    {
        var start = SimulatieBerekening.Start(Profiel, 1);
        var b = SimulatieBerekening.Standaard(start, 1);
        b.Kamerprijs = 40;
        b.ExtraKamers = 1;
        b.MarketingBudget = 100;
        b.MarketingFocus = "Jong volwassenen";
        b.MarketingKanaal = "Instagram";
        b.PersoneelTraining = "Hoog";
        b.OnderhoudsNiveau = "Maximaal";
        b.DuurzaamheidMaatregel = "Isolatie";
        Assert.Equal(438m, SimulatieBerekening.FinanceUitgaven(b, [], true, 1));
        Assert.Equal(225m, SimulatieBerekening.PeopleUitgaven(b, true, 1, true));
        var t = SimulatieBerekening.Bereken(Profiel, start, b, [], new Dictionary<string, decimal>(), true);
        Assert.Equal(30, t.GeboekteNachten);
        Assert.Equal(2, t.AantalKamers);
        Assert.Equal(650m, t.Budget);
        Assert.Equal(16.3m, t.Rondescore);
        Assert.Equal(0m, SimulatieBerekening.MaatregelKosten("Isolatie", [b], true, 2));
        Assert.Equal(20m, SimulatieBerekening.Besparing(["Isolatie", "Isolatie"], 2));
        var tweede = SimulatieBerekening.Standaard(t, 2);
        tweede.Kamerprijs = 45;
        tweede.MarketingBudget = 100;
        tweede.MarketingFocus = "Jong volwassenen";
        tweede.MarketingKanaal = "Instagram";
        tweede.PersoneelTraining = "Gemiddeld";
        tweede.OnderhoudsNiveau = "Maximaal";
        tweede.DuurzaamheidMaatregel = "Ventilatie en waterbesparing";
        var eind = SimulatieBerekening.Bereken(Profiel, t, tweede, [b], new Dictionary<string, decimal>(), true);
        Assert.Equal(50, eind.GeboekteNachten);
        Assert.Equal(1335m, eind.Budget);
    }

    [Fact]
    public void KostenGroeienMeeMetDeActieveKamersEnPloeg()
    {
        Assert.Equal(700m, SimulatieBerekening.Bouwkosten(1, 2));
        Assert.Equal(500m, SimulatieBerekening.Bouwkosten(3, 1));
        var b = SimulatieBerekening.Standaard(SimulatieBerekening.Start(Profiel, 1), 1);
        b.PersoneelTraining = "Basis";
        b.AantalMedewerkers = 3;
        Assert.Equal(340m, SimulatieBerekening.PeopleUitgaven(b, true, 1, true));
        Assert.Equal(120m, SimulatieBerekening.PeopleUitgaven(b, true, 3, true));
        b.Energiecontract = "Groen";
        Assert.Equal(100m, SimulatieBerekening.FinanceUitgaven(b, [], true, 1));
        Assert.Equal(75m, SimulatieBerekening.FinanceUitgaven(b, [], true));
    }
}
