using Gameflow.Api.Dtos;
using Gameflow.Api.Data;
using Gameflow.Api.Accounts;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class LoginTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    [Fact]
    public async Task RegisterTest() {
        
    }
}