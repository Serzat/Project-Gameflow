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
            Kamerprijs = 50m,
            MarketingBudget = 50m, 
            MarketingFocus = "Alle Doelgroepen",
            AantalMedewerkers = 35,
            TypeInvestering = "Spa & Wellness",
            InvesteringKosten = 50m,
            DuurzaamheidMaatregel = "Zonnepanelen installeren",
            DuurzaamheidKosten = 50m,
            OnderhoudsNiveau = "Minimaal"
            
        };
        
        //dto voor extra beslissingen
        var dto = new ExtrabeslissingenDto {
            DoelGroep = "Studenten",
            MarketingKanaal = "Instagram",
            PersoneelTraining = "Basis",
            Korting = 20
        };
        
        //Act-----------------------------------------------------------------------------------------------------------
        await contextBeslissingen.PostData(1, "beach", 3, dto2);
        await contextExtraBeslissingen.PostData(1, "beach", 3, dto);
        
        var beslissingen = database.beslissingen.FirstOrDefault(
            e => e.ResortType == "beach" && e.RondeNummer == 3); 
        var extraBeslissingen = database.beslissingen.FirstOrDefault(
            e => e.ResortType == "beach" && e.RondeNummer == 3); 
        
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
        Assert.Equal(beslissingen.ResortType, extraBeslissingen.ResortType);
        Assert.Equal(beslissingen.RondeNummer, extraBeslissingen.RondeNummer);
        Assert.Equal(beslissingen.PersoneelTraining, extraBeslissingen.PersoneelTraining);
        Assert.Equal(beslissingen.DoelGroep, extraBeslissingen.DoelGroep);
        Assert.Equal(beslissingen.Korting, extraBeslissingen.Korting);
        Assert.Equal(beslissingen.MarketingKanaal, extraBeslissingen.MarketingKanaal);
    }
    
    [Fact]
    public async Task UpdateExtraBeslissingenTests() {
        //Arrange-------------------------------------------------------------------------------------------------------
        var database = TestDbContext();
        var contextBeslissingen = new BeslissingenService(database);
        var contextExtraBeslissingen = new ExtrabeslissingenService(database);
        
        //oude beslissingen gevens (ga ik in assert vergelijken met de nieuwe gegevens)
        var dto1 = new BeslissingInputDto {
            Kamerprijs = 50m,
            MarketingBudget = 50m, 
            MarketingFocus = "Alle Doelgroepen",
            AantalMedewerkers = 35,
            TypeInvestering = "Spa & Wellness",
            InvesteringKosten = 50m,
            DuurzaamheidMaatregel = "Zonnepanelen installeren",
            DuurzaamheidKosten = 50m,
            OnderhoudsNiveau = "Minimaal"
            
        };
        
        var dto2 = new ExtrabeslissingenDto {
            DoelGroep = "Studenten",
            MarketingKanaal = "Instagram",
            PersoneelTraining = "Basis",
            Korting = 20
        };
        
        //oude gegevens posten
        await contextBeslissingen.PostData(1, "beach", 3, dto1);
        await contextExtraBeslissingen.PostData(1, "beach", 3, dto2);
        
        //oude gegevens ophalen
        var oudeExtraBeslissingen = database.beslissingen
            .Where(t => t.ResortType == "beach" && t.RondeNummer == 3)
            .Select(t => new {
                t.MarketingKanaal,
                t.PersoneelTraining,
                t.Korting,
                t.DoelGroep
            })
            .FirstOrDefault();
        
        //Ik heb hieronder een extra beslissingen dto met aanpassingen (de update)
        var dto3 = new ExtrabeslissingenDto {
            DoelGroep = "Gezinnen",
            MarketingKanaal = "X",
            PersoneelTraining = "Gemiddeld",
            Korting = 50
        };
        
        //Act-----------------------------------------------------------------------------------------------------------
        //hieronder update ik de oude extra beslissing gegevens met de nieuwe
        await contextExtraBeslissingen.PostData(1, "beach", 3, dto3);
        var updatedExtraBeslissingen = database.beslissingen.FirstOrDefault(t => t.ResortType == "beach" && t.RondeNummer == 3);
        
        //Assert--------------------------------------------------------------------------------------------------------
        Assert.NotNull(oudeExtraBeslissingen);
        Assert.NotNull(updatedExtraBeslissingen);
        
        Assert.NotEqual(oudeExtraBeslissingen.DoelGroep, updatedExtraBeslissingen.DoelGroep);
        Assert.NotEqual(oudeExtraBeslissingen.MarketingKanaal, updatedExtraBeslissingen.MarketingKanaal);
        Assert.NotEqual(oudeExtraBeslissingen.PersoneelTraining, updatedExtraBeslissingen.PersoneelTraining);
        Assert.NotEqual(oudeExtraBeslissingen.Korting, updatedExtraBeslissingen.Korting);
        
        Assert.Equal(updatedExtraBeslissingen.PersoneelTraining, dto3.PersoneelTraining);
        Assert.Equal(updatedExtraBeslissingen.DoelGroep, dto3.DoelGroep);
        Assert.Equal(updatedExtraBeslissingen.Korting, dto3.Korting);
        Assert.Equal(updatedExtraBeslissingen.MarketingKanaal, dto3.MarketingKanaal);
        
    }

    [Fact]
    public async Task ExtraZonderStandaardBeslissingenGeeftFalseTest() {
        //Arrange: geen standaard beslissingen voor winter in ronde 1
        var database = TestDbContext();
        var contextExtraBeslissingen = new ExtrabeslissingenService(database);

        //Act
        var gelukt = await contextExtraBeslissingen.PostData(1, "winter", 1, new ExtrabeslissingenDto { Korting = 10 });

        //Assert
        Assert.False(gelukt);
        Assert.Empty(database.beslissingen);
    }
}