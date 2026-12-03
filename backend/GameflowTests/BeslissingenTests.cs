using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class BeslissingenTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    private static BeslissingInputDto MaakDto(decimal kamerprijs, int aantalMedewerkers) => new() {
        Kamerprijs = kamerprijs,
        MarketingBudget = 50m,
        MarketingFocus = "Alle Doelgroepen",
        AantalMedewerkers = aantalMedewerkers,
        TypeInvestering = "Spa & Welness",
        InvesteringKosten = 50m,
        DuurzaamheidMaatregel = "Zonnepanelen installeren",
        DuurzaamheidKosten = 50m,
        OnderhoudsNiveau = "Minimaal"
    };

    [Fact]
    public async Task PostBeslissingTest() {
        //Arrange
        var database = TestDbContext();
        var context = new BeslissingenService(database);
        var dto = MaakDto(50m, 35);

        //Act
        await context.PostData("beach", 3, dto);
        var beslissingenFromDb = database.beslissingen.FirstOrDefault(
            t => t.ResortType == "beach" && t.RondeNummer == 3);

        //Assert
        Assert.NotNull(beslissingenFromDb);
        Assert.Equal("beach", beslissingenFromDb.ResortType);
        Assert.Equal(3, beslissingenFromDb.RondeNummer);
        Assert.Equal(dto.Kamerprijs, beslissingenFromDb.Kamerprijs);
    }

    [Fact]
    public async Task UpdateBestaandeBeslissingenTest() {
        //Arrange: eerst een beslissing voor beach in ronde 4
        var database = TestDbContext();
        var context = new BeslissingenService(database);
        await context.PostData("beach", 4, MaakDto(100m, 20));

        //Act: hetzelfde team en dezelfde ronde nog een keer, met andere waarden
        await context.PostData("beach", 4, MaakDto(1000m, 80));

        //Assert: nog steeds één rij, met de nieuwe waarden
        var rijen = database.beslissingen.Where(t => t.ResortType == "beach" && t.RondeNummer == 4).ToList();
        Assert.Single(rijen);
        Assert.Equal(80, rijen[0].AantalMedewerkers);
        Assert.Equal(1000m, rijen[0].Kamerprijs);
    }

    [Fact]
    public async Task TweeTeamsKrijgenElkEenEigenRijTest() {
        //Arrange
        var database = TestDbContext();
        var context = new BeslissingenService(database);

        //Act: beach en winter beslissen allebei in ronde 1
        await context.PostData("beach", 1, MaakDto(80m, 10));
        await context.PostData("winter", 1, MaakDto(120m, 15));

        //Assert: twee aparte rijen, elk met de eigen kamerprijs
        Assert.Equal(2, database.beslissingen.Count(t => t.RondeNummer == 1));
        Assert.Equal(80m, database.beslissingen.Single(t => t.ResortType == "beach").Kamerprijs);
        Assert.Equal(120m, database.beslissingen.Single(t => t.ResortType == "winter").Kamerprijs);
    }

    [Fact]
    public async Task HuidigeRondeZonderStandIsRondeEenTest() {
        //Arrange: lege database, geen competitie en geen TeamStanden
        var database = TestDbContext();
        var context = new BeslissingenService(database);

        //Act
        var ronde = await context.HuidigeRondeAsync("beach");

        //Assert
        Assert.Equal(1, ronde);
    }
}