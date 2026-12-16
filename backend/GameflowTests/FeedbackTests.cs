using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

// Tests voor de feedback die een team na een ronde krijgt (FeedbackService).
// Startprofiel in deze tests: bezetting 40%, gasttevredenheid 50, duurzaamheid 30.
public class FeedbackTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    private FeedbackService MaakService(GameflowDb database) =>
        new FeedbackService(database, new RanglijstService(database, new StartprofielService(database)));

    // Maakt een competitie met een beachteam en een startprofiel
    private async Task<int> MaakCompetitieAsync(GameflowDb database) {
        var competitie = new Competitie { Naam = "Test", AantalTeams = 1, Modus = "standaard", IsGestart = true };
        database.Competities.Add(competitie);
        await database.SaveChangesAsync();

        var profiel = new ResortStartprofiel {
            Modus = "standaard", ResortType = "beach", Locatie = "Test",
            Startbudget = 2500, AantalKamers = 5, AantalMedewerkers = 2, Bezettingsgraad = 40,
            Kamerprijs = 45, Gasttevredenheid = 50, Personeelstevredenheid = 50,
            Duurzaamheidsscore = 30, Marktaandeel = 2
        };
        database.ResortStartprofielen.Add(profiel);
        await database.SaveChangesAsync();

        database.Teams.Add(new Team {
            Naam = "Beach Resort", ResortType = "beach",
            CompetitieId = competitie.Id, StartprofielId = profiel.Id
        });
        await database.SaveChangesAsync();

        return competitie.Id;
    }

    [Fact]
    public async Task ZonderCompetitieGeenFeedbackTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);

        //Act
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert
        Assert.Null(feedback);
    }

    [Fact]
    public async Task ZonderBerekendeRondeGeenFeedbackTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        await MaakCompetitieAsync(database);

        //Act: er is nog geen TeamStand, dus nog geen ronde berekend
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert
        Assert.Null(feedback);
    }
    [Fact]
    public async Task GestegenKpiStaatBijWatGingGoedTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        int competitieId = await MaakCompetitieAsync(database);

        // Ronde 1: bezetting van 40% (start) naar 60%
        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1,
            Bezettingsgraad = 60, Gasttevredenheid = 50, Duurzaamheidsscore = 30, Winst = 100
        });
        await database.SaveChangesAsync();

        //Act
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert
        Assert.NotNull(feedback);
        Assert.Equal(1, feedback.RondeNummer);
        Assert.Contains("De bezettingsgraad is gestegen.", feedback.WatGingGoed);
        Assert.Equal("+20%", feedback.Kpis.First(k => k.Naam == "Bezettingsgraad").Verschil);
    }

    [Fact]
    public async Task GedaaldeKpiGeeftAdviesTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        int competitieId = await MaakCompetitieAsync(database);

        // Ronde 1: 60% bezetting, ronde 2: gedaald naar 30%
        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1,
            Bezettingsgraad = 60, Gasttevredenheid = 50, Duurzaamheidsscore = 30
        });
        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = 2,
            Bezettingsgraad = 30, Gasttevredenheid = 50, Duurzaamheidsscore = 30
        });
        await database.SaveChangesAsync();

        //Act
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert: ronde 2 wordt vergeleken met ronde 1, niet met het startprofiel
        Assert.NotNull(feedback);
        Assert.Equal(2, feedback.RondeNummer);
        Assert.Contains("De bezettingsgraad is gedaald.", feedback.WatKanBeter);
        Assert.Contains("De bezettingsgraad is nog laag.", feedback.WatKanBeter);
        Assert.Contains("Investeer in marketing om meer gasten aan te trekken.", feedback.Advies);
    }

    [Fact]
    public async Task ZonderKeuzesWordenStandaardkeuzesGetoondTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        int competitieId = await MaakCompetitieAsync(database);

        // Het team heeft in ronde 1 geen beslissingen ingediend
        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1,
            Bezettingsgraad = 40, Gasttevredenheid = 50, Duurzaamheidsscore = 30,
            Omzet = 1000, Kosten = 1200, Winst = -200
        });
        await database.SaveChangesAsync();

        //Act
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert
        Assert.NotNull(feedback);
        Assert.Contains(feedback.Beslissingen, b => b.Beslissing == "Geen keuzes ingediend" && !b.Positief);
        Assert.Contains(feedback.Beslissingen, b => b.Beslissing == "Financieel resultaat" && !b.Positief);
        Assert.Contains("Het resort maakt verlies.", feedback.WatKanBeter);
    }

    [Fact]
    public async Task TeamnaamEnPositieKloppenTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        int competitieId = await MaakCompetitieAsync(database);

        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = 1,
            Bezettingsgraad = 50, Gasttevredenheid = 50, Duurzaamheidsscore = 30, Rondescore = 40
        });
        await database.SaveChangesAsync();

        //Act
        var feedback = await context.GetFeedbackAsync("beach", CancellationToken.None);

        //Assert: één team in de competitie, dus positie 1 van 1
        Assert.NotNull(feedback);
        Assert.Equal("Beach Resort", feedback.TeamNaam);
        Assert.Equal(1, feedback.Positie);
        Assert.Equal(1, feedback.AantalTeams);
        Assert.Equal(40m, feedback.PuntenDezeRonde);
    }
}
