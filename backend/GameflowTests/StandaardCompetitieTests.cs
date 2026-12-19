using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json;

namespace GameflowTests;

public class StandaardCompetitieTests
{
    [Fact]
    public async Task AchtRondesMetTweeTeamsGevenDeVerwachteScoreEnFeedback()
    {
        // De testdatabase ondersteunt geen echte SQL-transacties.
        var opties = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        using var db = new GameflowDb(opties);
        db.Spelinstellingen.Add(new Spelinstelling { KansGlobaal = 0, KansIndividueel = 0 });
        db.Competities.Add(new Competitie { Id = 1, Naam = "Balans", AantalTeams = 2, Modus = "standaard", IsGestart = true });
        foreach (string type in new[] { "beach", "winter" })
        {
            var profiel = new ResortStartprofiel
            {
                Modus = "standaard", ResortType = type, Locatie = "Test", Startbudget = 2500,
                AantalKamers = 5, AantalMedewerkers = 2, Bezettingsgraad = 40, Kamerprijs = 45,
                Gasttevredenheid = 50, Personeelstevredenheid = 50, Duurzaamheidsscore = 30, Marktaandeel = 2
            };
            db.Teams.Add(new Team { Naam = type, ResortType = type, CompetitieId = 1, Startprofiel = profiel });
        }
        var pad = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "doelen.json");
        using var data = JsonDocument.Parse(File.ReadAllText(pad));
        foreach (var set in data.RootElement.GetProperty("sets").EnumerateArray())
        {
            if (set.GetProperty("modus").GetString() != "standaard") continue;
            int volgorde = 0;
            foreach (var doel in set.GetProperty("doelen").EnumerateArray())
                db.Doelen.Add(new Doel
                {
                    Modus = "standaard", ResortType = "alle", Level = set.GetProperty("level").GetInt32(),
                    Volgorde = ++volgorde, Kpi = doel.GetProperty("kpi").GetString()!,
                    Doelwaarde = doel.GetProperty("doelwaarde").GetDecimal()
                });
        }

        // Beach volgt de proef zonder events. Winter dient niets in.
        string[] bouw = ["Bar", "Gym", "Geen", "Geen", "Geen", "Geen", "Geen", "Geen"];
        for (int r = 1; r <= 8; r++)
        {
            db.Rondes.Add(new Ronde { CompetitieId = 1, Nummer = r, DuurMinuten = 3, GestartOpUtc = DateTime.UtcNow.AddMinutes(-60 + 4 * r) });
            db.beslissingen.Add(new Beslissingen
            {
                CompetitieId = 1, RondeNummer = r, ResortType = "beach",
                FinanceStatus = OnderdeelStatus.Ingediend, PeopleStatus = OnderdeelStatus.Goedgekeurd,
                Kamerprijs = r <= 2 ? 40 : r <= 6 ? 45 : 50, AantalMedewerkers = r <= 2 ? 2 : 3, MarketingBudget = 300,
                MarketingFocus = "Jong volwassenen", MarketingKanaal = "Instagram", TypeInvestering = bouw[r - 1],
                DuurzaamheidMaatregel = r == 1 ? "Ventilatie en waterbesparing" : r == 2 ? "Slimme aansturing en verlichting" : "Geen",
                OnderhoudsNiveau = r <= 2 ? "Normaal" : "Maximaal", Energiecontract = "Groen",
                PersoneelTraining = r <= 6 ? "Gemiddeld" : r == 7 ? "Basis" : "Geen",
                Gastenprogramma = r >= 3 && r <= 4 ? "Welkomstpakket" : "Geen",
                BudgetVerdeling = "50/50"
            });
        }
        await db.SaveChangesAsync();
        var simulatie = new SimulatieService(db, new EventService(db), new DoelService(db));
        await simulatie.VerwerkAfgelopenRondesAsync(1, default);
        await simulatie.VerwerkAfgelopenRondesAsync(1, default);
        Assert.Equal(16, db.TeamStanden.Count());
        var standen = db.TeamStanden.Where(t => t.ResortType == "beach").OrderBy(t => t.RondeNummer).ToList();
        Assert.Equal(new decimal[] { 2232, 2610, 3950, 5753, 8468, 11333, 15073, 18913 }, standen.Select(t => t.Budget));
        Assert.Equal(174, standen.Last().GevraagdeNachten);
        Assert.Equal(150, standen.Last().GeboekteNachten);
        var winter = db.TeamStanden.Where(t => t.ResortType == "winter").ToList();
        Assert.Equal(8, winter.Count);
        Assert.All(winter, t => { Assert.True(t.Winst < 0); Assert.Equal(0m, t.Rondescore); });
        Assert.False(db.BehaaldeDoelen.Any(d => d.ResortType == "winter"));
        var ranglijst = new RanglijstService(db, new StartprofielService(db));
        var uitslag = await ranglijst.GetRanglijstAsync("beach", default);
        Assert.True(uitslag.StandaardModus);
        Assert.Equal("beach", uitslag.Teams[0].ResortType);
        Assert.False(uitslag.Teams[0].BuitenKlassement);
        Assert.Equal(4, uitslag.Teams[0].AantalAanpakken);
        Assert.True(uitslag.Teams[1].BuitenKlassement);
        Assert.Equal(0m, uitslag.Teams[1].Score);
        Assert.Equal(8, uitslag.Teams[0].BehaaldeDoelen);
        Assert.Equal(70.0m, uitslag.Teams[0].Score);
        var feedback = await new FeedbackService(db, ranglijst).GetFeedbackAsync("beach", default);
        Assert.Equal(70.0m, feedback!.TotaalScore);
    }

    [Fact]
    public async Task ZelfdeEventHeeftDezelfdeInvloedEnWordtMaarEenKeerGeloot()
    {
        var opties = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new GameflowDb(opties);
        db.Competities.Add(new Competitie { Id = 1, Modus = "standaard", Naam = "Events", AantalTeams = 2 });
        db.Spelinstellingen.Add(new Spelinstelling { KansGlobaal = 0, KansIndividueel = 1 });
        db.SpelEvents.Add(new SpelEvent
        {
            Soort = "individueel", Titel = "Proef", Categorie = "markt", Omschrijving = "Extra vraag",
            ImpactBeach = 0, ImpactWinter = 1,
            Effecten = [new SpelEventEffect { Kpi = "bezettingsgraad", Waarde = 12 }]
        });
        await db.SaveChangesAsync();
        var service = new EventService(db);
        foreach (var type in new[] { "beach", "winter" })
        {
            var eerste = await service.GetEffectenVoorRondeAsync(type, 1, default, 1);
            Assert.Equal(9m, eerste["bezettingsgraad"]);
            var nieuws = await service.GetEventsVoorTeamAsync(type, 1, default, 1);
            Assert.Equal(9m, nieuws.Single().Effecten.Single().Waarde);
            Assert.Empty(await service.GetEffectenVoorRondeAsync(type, 2, default, 1));
        }
    }
}
