using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class StartschermTests
{
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    // Een speler aanmaken die (nog) wel of niet in een team zit
    private static User Speler(string id, string team = "") => new()
    {
        Id = id,
        UserName = id + "@test.nl",
        Email = id + "@test.nl",
        DisplayName = id,
        Team = team
    };

    [Fact]
    public async Task DeelnemenAanTeamMetPlekLukt()
    {
        // Arrange
        var database = TestDbContext();
        database.Users.Add(Speler("kacper"));
        await database.SaveChangesAsync();
        var service = new StartschermService(database);

        // Act
        var resultaat = await service.NeemDeelAsync("kacper", "beach", CancellationToken.None);

        // Assert
        Assert.Equal(DeelnameResultaat.Gelukt, resultaat);
        Assert.Equal("beach", database.Users.Single(u => u.Id == "kacper").Team);
    }

    [Fact]
    public async Task DeelnemenAanVolTeamLuktNiet()
    {
        // Arrange: beach heeft al 3 spelers
        var database = TestDbContext();
        database.Users.AddRange(
            Speler("a", "beach"), Speler("b", "beach"), Speler("c", "beach"),
            Speler("kacper"));
        await database.SaveChangesAsync();
        var service = new StartschermService(database);

        // Act
        var resultaat = await service.NeemDeelAsync("kacper", "beach", CancellationToken.None);

        // Assert
        Assert.Equal(DeelnameResultaat.TeamVol, resultaat);
        Assert.Equal("", database.Users.Single(u => u.Id == "kacper").Team);
    }

    [Fact]
    public async Task SpelerInTeamKanNietWisselen()
    {
        // Arrange
        var database = TestDbContext();
        database.Users.Add(Speler("kacper", "winter"));
        await database.SaveChangesAsync();
        var service = new StartschermService(database);

        // Act
        var resultaat = await service.NeemDeelAsync("kacper", "beach", CancellationToken.None);

        // Assert
        Assert.Equal(DeelnameResultaat.AlInTeam, resultaat);
    }

    [Fact]
    public async Task OnbekendTeamLuktNiet()
    {
        // Arrange
        var database = TestDbContext();
        database.Users.Add(Speler("kacper"));
        await database.SaveChangesAsync();
        var service = new StartschermService(database);

        // Act
        var resultaat = await service.NeemDeelAsync("kacper", "maan", CancellationToken.None);

        // Assert
        Assert.Equal(DeelnameResultaat.OnbekendTeam, resultaat);
    }

    [Fact]
    public async Task StartschermTeltSpelersPerTeam()
    {
        // Arrange
        var database = TestDbContext();
        database.Users.AddRange(
            Speler("a", "beach"), Speler("b", "beach"), Speler("c", "beach"),
            Speler("d", "city"));
        await database.SaveChangesAsync();
        var service = new StartschermService(database);

        // Act
        var resultaat = await service.GetStartschermAsync(null, CancellationToken.None);

        // Assert
        var beach = resultaat.Teams.Single(t => t.Id == "beach");
        var city = resultaat.Teams.Single(t => t.Id == "city");
        Assert.Equal(3, beach.Spelers);
        Assert.True(beach.Vol);
        Assert.Equal(1, city.Spelers);
        Assert.False(city.Vol);
        Assert.Null(resultaat.MijnTeam);
    }
}
