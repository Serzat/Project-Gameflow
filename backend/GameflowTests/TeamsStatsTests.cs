using Microsoft.EntityFrameworkCore;
using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Services;
namespace GameflowTests;

public class TeamsStatsTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    [Fact]
    public async Task PostTeamsStatsTest() {
        //Arrange
        var database = TestDbContext();
        var context = new TeamStatsService(database);

        var dto = new TeamsStatsInputDto {
            TeamNummer = 1,
            RondeNummer = 3,
            StartProfiel = 'A',
            ResortNaam = "Sunny Beach",
            Locatie = "Tropische eiland",
            HuidigBudget = 500000m,
            AantalKamers = 35,
            AantalMedewerkers = 80
        };

        //Act
        await context.postTS(dto);
        var teamStats = await context.getTS(1, 3);

        //Assert
        Assert.NotNull(teamStats);
        Assert.Equal(dto.StartProfiel, teamStats.StartProfiel);
        Assert.Equal(dto.ResortNaam, teamStats.ResortNaam);
        Assert.Equal(dto.Locatie, teamStats.Locatie);
        Assert.Equal(dto.HuidigBudget, teamStats.HuidigBudget);
        Assert.Equal(dto.AantalKamers, teamStats.AantalKamers);
        Assert.Equal(dto.AantalMedewerkers, teamStats.AantalMedewerkers);
    }
    
    [Fact]
    public async Task DeleteTeamsStatsTest() {
        //Arrange
        var database = TestDbContext();
        var context = new TeamStatsService(database);
        
        var dto = new TeamsStatsInputDto {
            TeamNummer = 1,
            RondeNummer = 3,
            StartProfiel = 'A',
            ResortNaam = "Sunny Beach",
            Locatie = "Tropische eiland",
            HuidigBudget = 500000m,
            AantalKamers = 35,
            AantalMedewerkers = 80
        };
        
        await context.postTS(dto);
        var teamStats = await context.getTS(1, 3);
        
        //Act
        await context.deleteTS(teamStats.Id);
        var tryGetTeamStats = await context.getTS(1, 3);
        
        //Assert
        Assert.NotNull(teamStats);
        Assert.Null(tryGetTeamStats);
    }
}