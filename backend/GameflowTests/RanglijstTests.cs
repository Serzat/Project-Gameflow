using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class RanglijstTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    [Fact]
    public async Task ZonderStandenIsHetRonde1Test() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert
        Assert.Equal(1, ranglijst.Ronde);
        Assert.Equal(4, ranglijst.Teams.Count);
    }

    [Fact]
    public async Task HoogsteScoreStaatBovenaanTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));

        database.TeamStanden.Add(new TeamStand {
            ResortType = "winter",
            RondeNummer = 1,
            Bezettingsgraad = 90,
            Gasttevredenheid = 90,
            Duurzaamheidsscore = 90
        });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);

        //Assert
        Assert.Equal("Winter Resort", ranglijst.Teams[0].Naam);
        Assert.Equal(90, ranglijst.Teams[0].Score);
    }

    [Fact]
    public async Task EigenTeamTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));

        //Act
        var ranglijst = await context.GetRanglijstAsync("beach", CancellationToken.None);
        var beach = ranglijst.Teams.First(t => t.Naam == "Beach Resort");
        var winter = ranglijst.Teams.First(t => t.Naam == "Winter Resort");

        //Assert
        Assert.True(beach.Eigen);
        Assert.False(winter.Eigen);
    }

    [Fact]
    public async Task TrendTest() {
        //Arrange
        var database = TestDbContext();
        var context = new RanglijstService(database, new StartprofielService(database));

        database.TeamStanden.Add(new TeamStand {
            ResortType = "winter",
            RondeNummer = 1,
            Bezettingsgraad = 60,
            Gasttevredenheid = 60,
            Duurzaamheidsscore = 60
        });
        database.TeamStanden.Add(new TeamStand {
            ResortType = "winter",
            RondeNummer = 2,
            Bezettingsgraad = 90,
            Gasttevredenheid = 90,
            Duurzaamheidsscore = 90
        });
        await database.SaveChangesAsync();

        //Act
        var ranglijst = await context.GetRanglijstAsync(null, CancellationToken.None);
        var winter = ranglijst.Teams.First(t => t.Naam == "Winter Resort");

        //Assert: score ging van 60 naar 90, dus de trend is +30
        Assert.Equal(2, ranglijst.Ronde);
        Assert.Equal(90, winter.Score);
        Assert.Equal(30, winter.Trend);
    }
}
