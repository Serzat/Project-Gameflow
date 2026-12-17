using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

// De ranglijst toont alleen de teams en standen van één competitie.
// De score is 60% behaalde doelen + 40% gemiddelde rondescore (ScoreBerekening.Totaal).
// In deze tests zijn er geen doelen, dus score = 0,4 × gemiddelde rondescore.
public class RanglijstTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    // Maakt een competitie met een beach- en een winterteam, elk met een startprofiel
    private async Task<int> MaakCompetitieAsync(GameflowDb database) {
        var competitie = new Competitie { Naam = "Test", AantalTeams = 2, Modus = "standaard", IsGestart = true };
        database.Competities.Add(competitie);
        await database.SaveChangesAsync();

        foreach (var type in new[] { "beach", "winter" }) {
            var profiel = new ResortStartprofiel {
                Modus = "standaard", ResortType = type, Locatie = "Test",
                Startbudget = 2500, AantalKamers = 5, AantalMedewerkers = 2, Bezettingsgraad = 40,
                Kamerprijs = 45, Gasttevredenheid = 50, Personeelstevredenheid = 50,
                Duurzaamheidsscore = 30, Marktaandeel = 2
            };
            database.ResortStartprofielen.Add(profiel);
            await database.SaveChangesAsync();

            database.Teams.Add(new Team {
                Naam = char.ToUpper(type[0]) + type[1..] + " Resort",
                ResortType = type,
                CompetitieId = competitie.Id,
                StartprofielId = profiel.Id
            });
        }
        await database.SaveChangesAsync();

        return competitie.Id;
    }

    [Fact]
    public async Task ZonderCompetitieIsDeRanglijstLeegTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert
        Assert.Equal(0, ranglijst.Ronde);
        Assert.Empty(ranglijst.Teams);
    }

    [Fact]
    public async Task AlleenTeamsVanDeCompetitieTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        await MaakCompetitieAsync(database);

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert: 2 deelnemers, niet alle 4 de resorttypes
        Assert.Equal(2, ranglijst.Teams.Count);
    }

    [Fact]
    public async Task HoogsteScoreStaatBovenaanTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1, Rondescore = 50 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "winter", RondeNummer = 1, Rondescore = 90 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert: 0,4 × 90 = 36
        Assert.Equal("Winter Resort", ranglijst.Teams[0].Naam);
        Assert.Equal(36m, ranglijst.Teams[0].Score);
    }

    [Fact]
    public async Task StandenVanEenAndereCompetitieTellenNietMeeTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        // Een stand van een andere (oude) competitie
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId + 99, ResortType = "winter", RondeNummer = 1, Rondescore = 90 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);
        var winter = ranglijst.Teams.First(t => t.ResortType == "winter");

        //Assert
        Assert.Equal(0, ranglijst.Ronde);
        Assert.Equal(0m, winter.Score);
    }

    [Fact]
    public async Task EigenTeamTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        await MaakCompetitieAsync(database);

        //Act
        var ranglijst = await context.GetRanglijstAsync("beach", CancellationToken.None);
        var beach = ranglijst.Teams.First(t => t.ResortType == "beach");
        var winter = ranglijst.Teams.First(t => t.ResortType == "winter");

        //Assert
        Assert.True(beach.Eigen);
        Assert.False(winter.Eigen);
    }

    [Fact]
    public async Task TrendTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "winter", RondeNummer = 1, Rondescore = 60 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "winter", RondeNummer = 2, Rondescore = 90 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);
        var winter = ranglijst.Teams.First(t => t.ResortType == "winter");

        //Assert: gemiddelde ronde 1 = 60 (score 24), t/m ronde 2 = 75 (score 30), trend +6
        Assert.Equal(2, ranglijst.Ronde);
        Assert.Equal(30m, winter.Score);
        Assert.Equal(6m, winter.Trend);
    }

    [Fact]
    public async Task WinstVanLaatsteRondeTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1, Winst = 300 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 2, Winst = 450 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);
        var beach = ranglijst.Teams.First(t => t.ResortType == "beach");

        //Assert: de winst van ronde 2, niet die van ronde 1
        Assert.Equal(450m, beach.Winst);
    }

    [Fact]
    public async Task VorigePlekVoorDePijltjesTest() {
        //Arrange: in ronde 1 staat beach bovenaan, in ronde 2 haalt winter hem in
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1, Rondescore = 80 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "winter", RondeNummer = 1, Rondescore = 40 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 2, Rondescore = 40 });
        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "winter", RondeNummer = 2, Rondescore = 100 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);
        var beach = ranglijst.Teams.First(t => t.ResortType == "beach");
        var winter = ranglijst.Teams.First(t => t.ResortType == "winter");

        //Assert: winter staat nu 1e (gemiddelde 70 tegen 60) en stond eerst 2e
        Assert.Equal("Winter Resort", ranglijst.Teams[0].Naam);
        Assert.Equal(2, winter.VorigePlek);
        Assert.Equal(1, beach.VorigePlek);
    }

    [Fact]
    public async Task InRonde1GeenVorigePlekTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand { CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1, Rondescore = 80 });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert: na ronde 1 is er nog geen vorige plek, dus geen pijltjes
        Assert.All(ranglijst.Teams, t => Assert.Null(t.VorigePlek));
    }
}
