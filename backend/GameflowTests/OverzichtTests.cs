using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;
namespace GameflowTests;

// Het overzicht toont de KPI's van de laatste berekende ronde,
// met daarnaast de waarde van de vorige ronde (of de startwaarde).
public class OverzichtTests {
    private GameflowDb TestDbContext()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var database = new GameflowDb(options);

        // Kans op events op 0, dan zijn de tests niet afhankelijk van toeval
        database.Spelinstellingen.Add(new Spelinstelling { KansGlobaal = 0, KansIndividueel = 0 });
        database.SaveChanges();

        return database;
    }

    private OverzichtService MaakService(GameflowDb database) =>
        new OverzichtService(database, new StartprofielService(database),
            new EventService(database), new DoelService(database));

    // Een startprofiel voor beach: 5 kamers, 40% bezetting, kamerprijs 45
    private void MaakStartprofiel(GameflowDb database) {
        database.ResortStartprofielen.Add(new ResortStartprofiel {
            Modus = "standaard", ResortType = "beach", Locatie = "Test",
            Startbudget = 2500, AantalKamers = 5, AantalMedewerkers = 2, Bezettingsgraad = 40,
            Kamerprijs = 45, Gasttevredenheid = 50, Personeelstevredenheid = 50,
            Duurzaamheidsscore = 30, Marktaandeel = 2
        });
        database.SaveChanges();
    }

    // Maakt een gestarte competitie met één beachteam
    private async Task<int> MaakCompetitieAsync(GameflowDb database) {
        MaakStartprofiel(database);
        var competitie = new Competitie { Naam = "Test", AantalTeams = 1, Modus = "standaard", IsGestart = true };
        database.Competities.Add(competitie);
        await database.SaveChangesAsync();

        var profiel = await database.ResortStartprofielen.FirstAsync();
        database.Teams.Add(new Team {
            Naam = "Beach Resort", ResortType = "beach",
            CompetitieId = competitie.Id, StartprofielId = profiel.Id
        });
        await database.SaveChangesAsync();

        return competitie.Id;
    }

    // Slaat de stand van een ronde op
    private async Task VoegStandToeAsync(GameflowDb database, int competitieId, int ronde, int bezetting, decimal budget = 2500) {
        database.TeamStanden.Add(new TeamStand {
            CompetitieId = competitieId, ResortType = "beach", RondeNummer = ronde,
            Budget = budget, AantalKamers = 5, AantalMedewerkers = 2, Bezettingsgraad = bezetting,
            Kamerprijs = 50, Winst = 100, Gasttevredenheid = 55, Personeelstevredenheid = 50,
            Duurzaamheidsscore = 30, Marktaandeel = 2
        });
        await database.SaveChangesAsync();
    }

    [Fact]
    public async Task OnbekendResortGeeftGeenOverzichtTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);

        //Act
        var overzicht = await context.GetOverzichtAsync("bestaatniet", "Speler", CancellationToken.None);

        //Assert
        Assert.Null(overzicht);
    }

    [Fact]
    public async Task ZonderCompetitieToontStartwaardenTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        MaakStartprofiel(database);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Speler", CancellationToken.None);

        //Assert: ronde 1, startwaarde 40% en nog geen vorige ronde
        var bezetting = overzicht!.Kpis.First(k => k.Key == "bezettingsgraad");
        Assert.Equal(1, overzicht.Ronde.Huidig);
        Assert.Equal(40, bezetting.Waarde);
        Assert.Null(bezetting.Vorige);
    }

    [Fact]
    public async Task NieuweStandWordtVergelekenMetStartwaardeTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        var competitieId = await MaakCompetitieAsync(database);
        await VoegStandToeAsync(database, competitieId, 1, 60);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Speler", CancellationToken.None);

        //Assert: nu 60%, daarvoor de startwaarde 40%
        var bezetting = overzicht!.Kpis.First(k => k.Key == "bezettingsgraad");
        Assert.Equal(60, bezetting.Waarde);
        Assert.Equal(40, bezetting.Vorige);
    }

    [Fact]
    public async Task TweedeRondeWordtVergelekenMetEersteRondeTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        var competitieId = await MaakCompetitieAsync(database);
        database.Rondes.Add(new Ronde { Nummer = 2, CompetitieId = competitieId, GestartOpUtc = DateTime.UtcNow });
        await VoegStandToeAsync(database, competitieId, 1, 60);
        await VoegStandToeAsync(database, competitieId, 2, 70);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Speler", CancellationToken.None);

        //Assert
        var bezetting = overzicht!.Kpis.First(k => k.Key == "bezettingsgraad");
        Assert.Equal(2, overzicht.Ronde.Huidig);
        Assert.Equal(70, bezetting.Waarde);
        Assert.Equal(60, bezetting.Vorige);
    }

    [Fact]
    public async Task GeenCijfersUitEenLatereRondeTest() {
        //Arrange: ronde 2 is nog niet gestart, maar er staat al wel een stand
        var database = TestDbContext();
        var context = MaakService(database);
        var competitieId = await MaakCompetitieAsync(database);
        await VoegStandToeAsync(database, competitieId, 1, 60);
        await VoegStandToeAsync(database, competitieId, 2, 70);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Speler", CancellationToken.None);

        //Assert: het overzicht blijft op ronde 1
        var bezetting = overzicht!.Kpis.First(k => k.Key == "bezettingsgraad");
        Assert.Equal(1, overzicht.Ronde.Huidig);
        Assert.Equal(60, bezetting.Waarde);
    }

    [Fact]
    public async Task BezetteKamersWordenBerekendTest() {
        //Arrange: 5 kamers en 60% bezetting
        var database = TestDbContext();
        var context = MaakService(database);
        var competitieId = await MaakCompetitieAsync(database);
        await VoegStandToeAsync(database, competitieId, 1, 60);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Speler", CancellationToken.None);

        //Assert: 60% van 5 kamers = 3 kamers
        var kamers = overzicht!.Kpis.First(k => k.Key == "bezetteKamers");
        Assert.Equal(3, kamers.Waarde);
        Assert.Equal(2, kamers.Vorige);
    }

    [Fact]
    public async Task TeamInfoToontBudgetVanNuTest() {
        //Arrange
        var database = TestDbContext();
        var context = MaakService(database);
        var competitieId = await MaakCompetitieAsync(database);
        await VoegStandToeAsync(database, competitieId, 1, 60, budget: 2300);

        //Act
        var overzicht = await context.GetOverzichtAsync("beach", "Kacper", CancellationToken.None);

        //Assert: budget van nu, kamerprijs van de start
        Assert.Equal("Kacper", overzicht!.Team.Speler);
        Assert.Equal(2300, overzicht.Team.Budget);
        Assert.Equal(45, overzicht.Team.Startprijs);
        Assert.Equal(8, overzicht.Kpis.Count);
    }
}
