using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class StartprofielTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    [Fact]
    public async Task ZonderInstellingIsModusStandaardTest() {
        //Arrange
        var database = TestDbContext();
        var context = new StartprofielService(database);

        //Act
        var modus = await context.GetGekozenModusAsync(CancellationToken.None);

        //Assert
        Assert.Equal("standaard", modus);
    }

    [Fact]
    public async Task KiesModusTest() {
        //Arrange
        var database = TestDbContext();
        var context = new StartprofielService(database);

        //Act
        await context.KiesModusAsync("custom", CancellationToken.None);
        var modus = await context.GetGekozenModusAsync(CancellationToken.None);

        //Assert
        Assert.Equal("custom", modus);
    }

    [Fact]
    public async Task GetProfielTest() {
        //Arrange
        var database = TestDbContext();
        var context = new StartprofielService(database);

        database.ResortStartprofielen.Add(new ResortStartprofiel {
            Modus = "standaard",
            ResortType = "beach",
            Locatie = "Tropisch eiland",
            Startbudget = 500000m,
            AantalKamers = 40,
            AantalMedewerkers = 20,
            Bezettingsgraad = 75,
            Kamerprijs = 120m,
            Gasttevredenheid = 70,
            Personeelstevredenheid = 65,
            Duurzaamheidsscore = 50,
            Marktaandeel = 25
        });
        await database.SaveChangesAsync();

        //Act
        var profiel = await context.GetProfielAsync("beach", CancellationToken.None);

        //Assert
        Assert.NotNull(profiel);
        Assert.Equal("beach", profiel.ResortType);
        Assert.Equal("Tropisch eiland", profiel.Locatie);
        Assert.Equal(500000m, profiel.Startbudget);
        Assert.Equal(40, profiel.AantalKamers);
    }

    [Fact]
    public async Task OnbekendResortGeeftNullTest() {
        //Arrange
        var database = TestDbContext();
        var context = new StartprofielService(database);

        //Act
        var profiel = await context.GetProfielAsync("bestaatniet", CancellationToken.None);

        //Assert
        Assert.Null(profiel);
    }

    // Startprofiel voor de scoretests: startbudget 2500, marktaandeel 2
    private static StartprofielResponse TestProfiel() =>
        new("beach", "Bali", 2500, 5, 2, 40, 45, 50, 50, 30, 2);

    [Fact]
    public void ScoreBerekeningAllesOpDeNormTest() {
        //Arrange: elke KPI haalt precies de norm
        var stand = new TeamStand {
            ResortType = "beach",
            Budget = 10000,            // 4 x startbudget
            Winst = 2000,              // 80% van startbudget
            Bezettingsgraad = 75,
            Gasttevredenheid = 100,
            Personeelstevredenheid = 100,
            Duurzaamheidsscore = 70,   // norm duurzaamheid is 70
            Marktaandeel = 4           // 2 x startmarktaandeel
        };

        //Act
        var score = ScoreBerekening.Bereken(stand, TestProfiel());

        //Assert: alle punten = 100
        Assert.Equal(100m, score);
    }

    [Fact]
    public void ScoreBerekeningOnderDeNormTest() {
        //Arrange
        var stand = new TeamStand {
            ResortType = "beach",
            Budget = 5000,             // helft van de norm: 7,5 van 15
            Winst = 1000,              // helft van de norm: 10 van 20
            Bezettingsgraad = 45,      // 45 / 75: 9 van 15
            Gasttevredenheid = 50,     // 7,5 van 15
            Personeelstevredenheid = 50, // 5 van 10
            Duurzaamheidsscore = 35,   // helft van 70: 5 van 10
            Marktaandeel = 2           // helft van de norm: 7,5 van 15
        };

        //Act
        var score = ScoreBerekening.Bereken(stand, TestProfiel());

        //Assert: 7,5 + 10 + 9 + 7,5 + 5 + 5 + 7,5 = 51,5
        Assert.Equal(51.5m, score);
    }

    [Fact]
    public void TotaalScoreTest() {
        //Act: gemiddelde KPI-score 80, 5 van de 10 doelen
        var totaal = ScoreBerekening.Totaal(80, 5, 10);

        //Assert: 0,4 x 80 + 0,6 x 50 = 62
        Assert.Equal(62m, totaal);
    }
}