using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Data;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

public class ExtraBeslissingenTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new GameflowDb(options);
    }

    [Fact]
    public async Task PostExtraBeslissingenTest() {
        //Extra beslisingen werkt samen met standaard beslissingen. Daarom heb ik voor deze test ook even 
        //Standaard beslissingen aangemaakt.
        
        //Arrange-------------------------------------------------------------------------------------------------------
        var database = TestDbContext();
        var contextExtraBeslissingen = new ExtrabeslissingenService(database);
        var contextBeslissingen = new BeslissingenService(database);
        
        //dto voor standaard beslissingen
        var dto2 = new BeslissingInputDto {
            TeamNummer = 1,
            RondeNummer = 3, 
            Kamerprijs = 50m,
            MarketingBudget = 50m, 
            MarketingFocus = "Alle Doelgroepen",
            AantalMedewerkers = 35,
            TypeInvestering = "Spa & Welness",
            InvesteringKosten = 50m,
            DuurzaamheidMaatregel = "Zonnepanelen installeren",
            DuurzaamheidKosten = 50m,
            OnderhoudsNiveau = "Minimaal"
            
        };
        
        //dto voor extra beslissingen
        var dto = new ExtrabeslissingenDto {
            TeamNummer = 1,
            RondeNummer = 3,
            DoelGroep = "Studenten",
            MarketingKanaal = "Instagram",
            PersoneelTraining = "Basis",
            Korting = 20
        };
        
        //Act-----------------------------------------------------------------------------------------------------------
        await contextBeslissingen.PostData(dto2);
        await contextExtraBeslissingen.PostData(dto);
        
        var beslissingen = database.beslissingen.FirstOrDefault(
            e => e.TeamNummer == dto2.TeamNummer && e.RondeNummer == dto2.RondeNummer); 
        var extraBeslissingen = database.beslissingen.FirstOrDefault(
            e => e.TeamNummer == dto.TeamNummer && e.RondeNummer == dto.RondeNummer); 
        
        //Assert--------------------------------------------------------------------------------------------------------
        Assert.NotNull(beslissingen);
        Assert.NotNull(extraBeslissingen);
        
        //checken of dto gegevens overeenkomen met extra beslissingen gegevens in database
        Assert.Equal(dto.PersoneelTraining, extraBeslissingen.PersoneelTraining);
        Assert.Equal(dto.DoelGroep, extraBeslissingen.DoelGroep);
        Assert.Equal(dto.Korting, extraBeslissingen.Korting);
        Assert.Equal(dto.MarketingKanaal, extraBeslissingen.MarketingKanaal);
        
        //checken of extra beslissingen en standaard beslissingen samen zijn opgeslagen in 1 record door 
        //extra beslissingen gegevens te vergelijken met extra beslissingen gegevens vanuit standaard beslissingen
        Assert.Equal(beslissingen.TeamNummer, extraBeslissingen.TeamNummer);
        Assert.Equal(beslissingen.RondeNummer, extraBeslissingen.RondeNummer);
        Assert.Equal(beslissingen.PersoneelTraining, extraBeslissingen.PersoneelTraining);
        Assert.Equal(beslissingen.DoelGroep, extraBeslissingen.DoelGroep);
        Assert.Equal(beslissingen.Korting, extraBeslissingen.Korting);
        Assert.Equal(beslissingen.MarketingKanaal, extraBeslissingen.MarketingKanaal);
    }
}