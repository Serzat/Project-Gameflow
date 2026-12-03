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
}
