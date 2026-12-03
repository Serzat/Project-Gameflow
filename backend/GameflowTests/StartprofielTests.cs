using Gameflow.Api.Data;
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

    [Fact]
    public void ScoreBerekeningTest() {
        //Arrange
        int bezetting = 80;
        int gasttevredenheid = 70;
        int duurzaamheid = 60;

        //Act
        var score = ScoreBerekening.Bereken(bezetting, gasttevredenheid, duurzaamheid);

        //Assert: (80 + 70 + 60) / 3 = 70
        Assert.Equal(70, score);
    }
}
