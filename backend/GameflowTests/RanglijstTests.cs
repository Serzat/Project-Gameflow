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
}
