using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;

namespace GameflowTests;

public class StandaardBalansTests
{
    private static TeamStand EersteRonde(int prijs, int korting)
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);
        var vorige = SimulatieBerekening.Start(p, 12);
        var b = SimulatieBerekening.Standaard(vorige, 1);
        b.Kamerprijs = prijs;
        b.Korting = korting;
        b.AantalMedewerkers = 3;
        b.MarketingBudget = 300;
        b.MarketingFocus = "Jong volwassenen";
        b.MarketingKanaal = "Instagram";
        b.TypeInvestering = "Spa & Wellness";
        b.DuurzaamheidMaatregel = "Geen";
        b.OnderhoudsNiveau = "Maximaal";
        b.Energiecontract = "Groen";
        b.PersoneelTraining = "Gemiddeld";
        b.Gastenprogramma = "Welkomstpakket";
        return SimulatieBerekening.Bereken(p, vorige, b, [], new Dictionary<string, decimal>(), standaardModus: true);
    }

    [Fact]
    public void DureEersteRondeZonderEvents()
    {
        var t = EersteRonde(40, 0);
        Assert.Equal(52, t.Bezettingsgraad);
        Assert.Equal(1485m, t.Budget);
        Assert.Equal(66, t.Gasttevredenheid);
        Assert.Equal(54, t.Personeelstevredenheid);
        Assert.Equal(33, t.Duurzaamheidsscore);
        Assert.Equal(17.1m, t.Rondescore);
    }

    [Fact]
    public void ZelfdeNettoPrijsGeeftZelfdeResultaat()
    {
        var a = EersteRonde(40, 0);
        var b = EersteRonde(50, 20);
        Assert.Equal(a.Winst, b.Winst);
        Assert.Equal(a.Rondescore, b.Rondescore);
        Assert.Equal(a.Bezettingsgraad, b.Bezettingsgraad);
    }

    [Fact]
    public void ExtraKortingNaDeGrensKostWinst()
    {
        var a = EersteRonde(40, 10);
        var b = EersteRonde(40, 25);
        Assert.Equal(a.Bezettingsgraad, b.Bezettingsgraad);
        Assert.Equal(a.Gasttevredenheid, b.Gasttevredenheid);
        Assert.True(a.Winst > b.Winst);
    }

    [Fact]
    public void StandaardTeltKpiVoorZestigProcent()
    {
        Assert.Equal(62m, ScoreBerekening.Totaal(70, 5, 10, true));
    }

    [Fact]
    public void OngewijzigdFormulierBlijftPassiefOokBijEenGunstigEvent()
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);
        var vorige = SimulatieBerekening.Start(p, 1);
        Assert.Equal(0m, ScoreBerekening.Bereken(vorige, p, true));
        var b = SimulatieBerekening.Standaard(vorige, 1);
        b.FinanceStatus = b.PeopleStatus = OnderdeelStatus.Ingediend;
        var effecten = new Dictionary<string, decimal> { ["budget"] = 5000, ["bezettingsgraad"] = 90 };
        var t = SimulatieBerekening.Bereken(p, vorige, b, [], effecten, true);
        Assert.Equal(15, t.Bezettingsgraad);
        Assert.Equal(-730m, t.Winst);
        Assert.Equal(1770m, t.Budget);
        Assert.Equal(0m, t.Rondescore);
        b.MarketingBudget = 100;
        b.PeopleStatus = OnderdeelStatus.Teruggestuurd;
        var gebruikt = SimulatieBerekening.Samenstellen(b, SimulatieBerekening.Standaard(vorige, 1));
        Assert.True(SimulatieBerekening.Passief(vorige, gebruikt, []));
        b.PeopleStatus = OnderdeelStatus.Goedgekeurd;
        Assert.False(SimulatieBerekening.Passief(vorige, b, []));
    }

    [Fact]
    public void HerhalingTeltOokMetKortingEnAndereKanaalnaam()
    {
        var historie = new List<Beslissingen>();
        for (int r = 1; r <= 6; r++)
        {
            var b = new Beslissingen { RondeNummer = r, AantalMedewerkers = 2,
                MarketingBudget = 100, MarketingKanaal = r == 1 ? "Instagram" : "Threads",
                Kamerprijs = r == 1 ? 40 : 50, Korting = r == 1 ? 0 : 20 };
            Assert.Equal(new[] { 0, 0, 6, 12, 18, 18 }[r - 1], SimulatieBerekening.Vraagverlies(b, historie));
            historie.Add(b);
        }
        Assert.Equal(1, SimulatieBerekening.AantalAanpakken(historie));
        historie[4].AantalMedewerkers = 3;
        historie[5].MarketingBudget = 300;
        Assert.Equal(3, SimulatieBerekening.AantalAanpakken(historie));
    }

    [Fact]
    public void BouwBetaaltEenKeerEnLevertPasVolgendeRondeKamersOp()
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);
        var start = SimulatieBerekening.Start(p, 1);
        var events = new Dictionary<string, decimal>();
        var b = SimulatieBerekening.Standaard(start, 1);
        b.Kamerprijs = 40;
        var zonder = SimulatieBerekening.Bereken(p, start, b, [], events, true);
        b.ExtraKamers = 2;
        Assert.Equal(0, SimulatieBerekening.Samenstellen(b, SimulatieBerekening.Standaard(start, 1)).ExtraKamers);
        b.FinanceStatus = OnderdeelStatus.Ingediend;
        var met = SimulatieBerekening.Bereken(p, start, b, [], events, true);
        Assert.Equal(zonder.Omzet, met.Omzet);
        Assert.Equal(zonder.Budget - 1200m, met.Budget);
        Assert.Equal(7, met.AantalKamers);
        var tweede = SimulatieBerekening.Standaard(met, 2);
        tweede.Kamerprijs = 45;
        Assert.Equal(0m, SimulatieBerekening.FinanceUitgaven(tweede, [b], true));
        var eind = SimulatieBerekening.Bereken(p, met, tweede, [b], events, true);
        Assert.Equal(7, eind.AantalKamers);
        Assert.Equal(27, eind.Bezettingsgraad);
    }

    [Fact]
    public void EffectenBijVijfenzeventigPunten()
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, 75, 75, 30, 2);
        var start = SimulatieBerekening.Start(p, 1);
        var b = SimulatieBerekening.Standaard(start, 1);
        b.OnderhoudsNiveau = "Maximaal";
        b.PersoneelTraining = "Hoog";
        b.Gastenprogramma = "Activiteitenprogramma";
        Assert.Equal(300m, SimulatieBerekening.FinanceUitgaven(b, [], true));
        Assert.Equal(850m, SimulatieBerekening.PeopleUitgaven(b, true));
        var t = SimulatieBerekening.Bereken(p, start, b, [], new Dictionary<string, decimal>(), true);
        Assert.Equal(80, t.Personeelstevredenheid);
        Assert.Equal(80, t.Gasttevredenheid);
        Assert.Equal(40m, SimulatieBerekening.Besparing(["Isolatie", "Isolatie"]));
    }

    [Fact]
    public void NieuweMedewerkersKostenEenKeerWervingEnDaarnaLoon()
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 3, 40, 45, 50, 50, 30, 2);
        var start = SimulatieBerekening.Start(p, 1);
        var events = new Dictionary<string, decimal>();
        var b = SimulatieBerekening.Standaard(start, 1);
        b.OnderhoudsNiveau = "Normaal";
        var zonder = SimulatieBerekening.Bereken(p, start, b, [], events, true);
        b.AantalMedewerkers = 5;
        Assert.Equal(3, SimulatieBerekening.Samenstellen(b, SimulatieBerekening.Standaard(start, 1)).AantalMedewerkers);
        b.PeopleStatus = OnderdeelStatus.Ingediend;
        var met = SimulatieBerekening.Bereken(p, start, b, [], events, true);
        Assert.Equal(5, met.AantalMedewerkers);
        Assert.Equal(zonder.Omzet, met.Omzet);
        Assert.Equal(zonder.Kosten + 300m, met.Kosten);
        var tweede = SimulatieBerekening.Standaard(met, 2);
        Assert.Equal(5, tweede.AantalMedewerkers);
        Assert.Equal(0m, SimulatieBerekening.PeopleUitgaven(tweede, true, met.AantalMedewerkers));
        tweede.OnderhoudsNiveau = "Normaal";
        var eind = SimulatieBerekening.Bereken(p, met, tweede, [b], events, true);
        Assert.Equal(5, eind.AantalMedewerkers);
        Assert.Equal(2000m + 500 + 150 + 150 + 10 * eind.GeboekteNachten!.Value, eind.Kosten);
        tweede.AantalMedewerkers = 3;
        var ontslag = SimulatieBerekening.Bereken(p, met, tweede, [b], events, true);
        Assert.Equal(3, ontslag.AantalMedewerkers);
        Assert.Equal(eind.Kosten, ontslag.Kosten);
        Assert.Equal(eind.Personeelstevredenheid - 10, ontslag.Personeelstevredenheid);
    }

    [Theory]
    [InlineData(5, 1, 40)]
    [InlineData(5, 2, 80)]
    [InlineData(5, 3, 100)]
    [InlineData(7, 3, 85)]
    [InlineData(7, 4, 100)]
    public void PersoneelBegrenstDeBezetting(int kamers, int ploeg, int maximum)
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, kamers, ploeg, 40, 45, 50, 50, 30, 2);
        var start = SimulatieBerekening.Start(p, 1);
        var b = SimulatieBerekening.Standaard(start, 1);
        b.OnderhoudsNiveau = "Normaal";
        var gunstig = new Dictionary<string, decimal> { ["bezettingsgraad"] = 200 };
        var eind = SimulatieBerekening.Bereken(p, start, b, [], gunstig, true);
        Assert.Equal(maximum, eind.Bezettingsgraad);
    }

    [Theory]
    [InlineData(5, 80)]
    [InlineData(7, 57)]
    [InlineData(10, 40)]
    public void MeerKamersGevenGeenExtraBoekingenOfWerkdruk(int kamers, int percentage)
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 3, 40, 45, 50, 50, 30, 2);
        var start = SimulatieBerekening.Start(p, 1);
        start.AantalKamers = kamers;
        start.GevraagdeNachten = start.GeboekteNachten = 120;
        start.Gasttevredenheid = 63;
        start.Bezettingsgraad = percentage;
        var b = SimulatieBerekening.Standaard(start, 2);
        b.OnderhoudsNiveau = "Normaal";
        var t = SimulatieBerekening.Bereken(p, start, b, [], new Dictionary<string, decimal>(), true);
        Assert.Equal(120, t.GevraagdeNachten);
        Assert.Equal(120, t.GeboekteNachten);
        Assert.Equal(percentage, t.Bezettingsgraad);
        Assert.Equal(5400m, t.Omzet);
        Assert.Equal(2700m + 100m * kamers, t.Kosten);
        Assert.Equal(50, t.Personeelstevredenheid);
        Assert.Equal(65, t.Gasttevredenheid);
        Assert.Equal(2m, t.Marktaandeel);
    }

    [Theory]
    [InlineData(5, 4, 150)]
    [InlineData(10, 3, 180)]
    [InlineData(10, 4, 204)]
    public void VraagBlijftZichtbaarBijTeWeinigKamersOfPersoneel(int kamers, int ploeg, int verwacht)
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, ploeg, 40, 45, 50, 50, 30, 2);
        var vorige = SimulatieBerekening.Start(p, 1);
        vorige.AantalKamers = kamers;
        vorige.GevraagdeNachten = vorige.GeboekteNachten = 60;
        var b = SimulatieBerekening.Standaard(vorige, 2);
        b.OnderhoudsNiveau = "Normaal";
        var events = new Dictionary<string, decimal> { ["bezettingsgraad"] = 100 };
        var t = SimulatieBerekening.Bereken(p, vorige, b, [], events, true);
        Assert.Equal(204, t.GevraagdeNachten);
        Assert.Equal(verwacht, t.GeboekteNachten);
        Assert.Equal(verwacht * 45m, t.Omzet);
    }

    [Theory]
    [InlineData("Slimme aansturing en verlichting", 90, 150)]
    [InlineData("Ventilatie en waterbesparing", 150, 250)]
    [InlineData("Isolatie", 240, 400)]
    [InlineData("Zonnepanelen installeren", 360, 600)]
    public void MaatregelBetaaltZichInZesRondesTerug(string keuze, int standaard, int custom)
    {
        var b = new Beslissingen { DuurzaamheidMaatregel = keuze, OnderhoudsNiveau = "Minimaal", TypeInvestering = "Geen" };
        Assert.Equal((decimal)standaard, SimulatieBerekening.FinanceUitgaven(b, [], true));
        Assert.Equal((decimal)custom, SimulatieBerekening.FinanceUitgaven(b, [], false));
        Assert.Equal(0m, SimulatieBerekening.FinanceUitgaven(b, [b], true));
        Assert.Equal((decimal)standaard, 6 * SimulatieBerekening.Besparing([keuze, keuze]));
    }

    [Fact]
    public void AlleenVerkochteNachtenLeverenExtraPuntenOp()
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);
        var t = SimulatieBerekening.Start(p, 1);
        t.GeboekteNachten = 150;
        t.Bezettingsgraad = 100;
        Assert.Equal(10m, ScoreBerekening.Bereken(t, p, true));
        t.AantalKamers = 6;
        t.Bezettingsgraad = 83;
        Assert.Equal(10m, ScoreBerekening.Bereken(t, p, true));
        t.GeboekteNachten = 180;
        t.Bezettingsgraad = 100;
        Assert.Equal(15m, ScoreBerekening.Bereken(t, p, true));
    }

    [Theory]
    [InlineData(50, 3, 6)]
    [InlineData(61, 2, 4)]
    [InlineData(75, 1, 4)]
    [InlineData(80, 1, 1)]
    [InlineData(85, 0, 1)]
    public void ExtraEffectNeemtAf(int tevreden, int gast, int personeel)
    {
        var p = new StartprofielResponse("beach", "Bali", 2500, 5, 2, 40, 45, tevreden, tevreden, 30, 2);
        var t = SimulatieBerekening.Start(p, 1);
        var b = SimulatieBerekening.Standaard(t, 2);
        b.OnderhoudsNiveau = "Normaal";
        var normaal = SimulatieBerekening.Bereken(p, t, b, [], new Dictionary<string, decimal>(), true);
        b.OnderhoudsNiveau = "Maximaal";
        b.PersoneelTraining = "Hoog";
        var hoog = SimulatieBerekening.Bereken(p, t, b, [], new Dictionary<string, decimal>(), true);
        Assert.Equal(gast, hoog.Gasttevredenheid - normaal.Gasttevredenheid);
        Assert.Equal(personeel, hoog.Personeelstevredenheid - normaal.Personeelstevredenheid);
        var eerder = new Beslissingen { RondeNummer = 1, OnderhoudsNiveau = "Maximaal", PersoneelTraining = "Hoog" };
        var weer = SimulatieBerekening.Bereken(p, t, b, [eerder], new Dictionary<string, decimal>(), true);
        Assert.Equal(Math.Min(gast, 2), weer.Gasttevredenheid - normaal.Gasttevredenheid);
        Assert.Equal(Math.Min(personeel, 4), weer.Personeelstevredenheid - normaal.Personeelstevredenheid);
    }
}
