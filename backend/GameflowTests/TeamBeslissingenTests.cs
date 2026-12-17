using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace GameflowTests;

// Stap 2 van de teamrollen: opslaan per onderdeel, met rolcontrole en status.
// De controle van de hele rij (actieve ronde, budget) zit in SimulatieService en wordt
// hier vervangen door "altijd goed", zodat we alleen de rollen en statussen testen.
public class TeamBeslissingenTests
{
    private const int Competitie = 1;
    private const int Ronde = 2;

    private static readonly Func<Beslissingen, Task<string?>> AltijdGoed = _ => Task.FromResult<string?>(null);

    private static GameflowDb MaakDb()
    {
        var options = new DbContextOptionsBuilder<GameflowDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new GameflowDb(options);

        // De stand na ronde 1: hier komen de standaardkeuzes vandaan
        db.TeamStanden.Add(new TeamStand
        {
            CompetitieId = Competitie, ResortType = "beach", RondeNummer = 1,
            Kamerprijs = 45, AantalMedewerkers = 2
        });
        db.SaveChanges();
        return db;
    }

    // Zet spelers met een rol in team beach
    private static void Spelers(GameflowDb db, params string[] rollen)
    {
        foreach (var rol in rollen)
        {
            db.Users.Add(new User { UserName = $"{rol}@test.nl", DisplayName = rol, Team = "beach", TeamRol = rol });
        }
        db.SaveChanges();
    }

    private static FinanceInputDto FinanceKeuze(decimal prijs = 50) => new()
    {
        Kamerprijs = prijs, Korting = 10, TypeInvestering = "Bar",
        DuurzaamheidMaatregel = "Isolatie", OnderhoudsNiveau = "Normaal"
    };

    private static PeopleInputDto PeopleKeuze(int medewerkers = 4) => new()
    {
        AantalMedewerkers = medewerkers, PersoneelTraining = "Basis", MarketingBudget = 300,
        MarketingFocus = "Ouderen", MarketingKanaal = "Instagram", DoelGroep = "Geen"
    };

    [Fact]
    public async Task FinanceSlaatOp_AlleenFinanceVeldenEnStatusConcept()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);

        var resultaat = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Gelukt, resultaat.Uitkomst);
        var rij = Assert.Single(db.beslissingen);
        Assert.Equal(50m, rij.Kamerprijs);
        Assert.Equal("Bar", rij.TypeInvestering);
        Assert.Equal(OnderdeelStatus.Concept, rij.FinanceStatus);
        // People heeft nog niets gedaan: zijn velden zijn de standaardkeuzes (uit de vorige stand)
        Assert.Equal(2, rij.AantalMedewerkers);
        Assert.Equal(0m, rij.MarketingBudget);
        Assert.Equal(OnderdeelStatus.Concept, rij.PeopleStatus);
    }

    [Fact]
    public async Task FinanceMagHetAantalMedewerkersNietWijzigen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        var resultaat = await service.SlaPeopleOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, PeopleKeuze(6), AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Verboden, resultaat.Uitkomst);
        Assert.Empty(db.beslissingen);
    }

    [Fact]
    public async Task PeopleOverschrijftDePrijsVanFinanceNiet()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);

        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(55), AltijdGoed);
        await service.SlaPeopleOpAsync(Competitie, "beach", Ronde, TeamRollen.People, PeopleKeuze(4), AltijdGoed);

        // Nog steeds één rij, met de keuzes van allebei
        var rij = Assert.Single(db.beslissingen);
        Assert.Equal(55m, rij.Kamerprijs);
        Assert.Equal(4, rij.AantalMedewerkers);
        Assert.Equal("Instagram", rij.MarketingKanaal);
        Assert.Null(rij.DoelGroep); // "Geen" wordt leeg opgeslagen
    }

    [Fact]
    public async Task NaIndienenKanFinanceNietMeerOpslaan()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);
        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(50), AltijdGoed);

        var indienen = await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);
        var opnieuw = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(55), AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Gelukt, indienen.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.AlIngediend, opnieuw.Uitkomst);
        var rij = Assert.Single(db.beslissingen);
        Assert.Equal(OnderdeelStatus.Ingediend, rij.FinanceStatus);
        Assert.Equal(OnderdeelStatus.Concept, rij.PeopleStatus); // People is los daarvan
        Assert.Equal(50m, rij.Kamerprijs);
    }

    [Fact]
    public async Task IndienenZonderOpslaan_GeeftFout()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.Finance);
        var service = new TeamBeslissingenService(db);

        var resultaat = await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);

        Assert.Equal(OnderdeelUitkomst.NogNietOpgeslagen, resultaat.Uitkomst);
    }

    [Fact]
    public async Task ManagerNeemtPeopleOverAlsNiemandDieRolHeeft()
    {
        // Team met alleen een manager en Finance: People ontbreekt
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);

        var people = await service.SlaPeopleOpAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, PeopleKeuze(3), AltijdGoed);
        var finance = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, FinanceKeuze(), AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Gelukt, people.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.Verboden, finance.Uitkomst); // Finance is er wel
    }

    [Fact]
    public async Task OngeldigeKeuze_WordtNietOpgeslagen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.Finance);
        var service = new TeamBeslissingenService(db);

        var resultaat = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(),
            _ => Task.FromResult<string?>("Onvoldoende budget voor deze keuzes."));

        Assert.Equal(OnderdeelUitkomst.Ongeldig, resultaat.Uitkomst);
        Assert.Empty(db.beslissingen);
    }

    // ---- Stap 4: de Resort manager ----

    // Finance heeft opgeslagen en ingediend; de manager kan nu reageren
    private static async Task<TeamBeslissingenService> FinanceIngediend(GameflowDb db)
    {
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);
        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(50), AltijdGoed);
        await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);
        return service;
    }

    [Fact]
    public async Task ManagerKeurtGoed_OnderdeelLigtVast()
    {
        var db = MaakDb();
        var service = await FinanceIngediend(db);

        var goed = await service.GoedkeurenAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, TeamBeslissingenService.Finance);
        var opslaan = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(55), AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Gelukt, goed.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.AlIngediend, opslaan.Uitkomst);
        Assert.Equal(OnderdeelStatus.Goedgekeurd, db.beslissingen.Single().FinanceStatus);
    }

    [Theory]
    [InlineData(TeamRollen.Finance)]
    [InlineData(TeamRollen.People)]
    public async Task AlleenDeManagerMagGoedkeurenEnTerugsturen(string rol)
    {
        var db = MaakDb();
        var service = await FinanceIngediend(db);

        var goed = await service.GoedkeurenAsync(Competitie, "beach", Ronde, rol, TeamBeslissingenService.Finance);
        var terug = await service.TerugsturenAsync(Competitie, "beach", Ronde, rol, TeamBeslissingenService.Finance, "Te duur");
        var notitie = await service.SlaNotitieOpAsync(Competitie, "beach", Ronde, rol, "Focus op gasten");

        Assert.Equal(OnderdeelUitkomst.Verboden, goed.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.Verboden, terug.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.Verboden, notitie.Uitkomst);
        Assert.Equal(OnderdeelStatus.Ingediend, db.beslissingen.Single().FinanceStatus);
    }

    [Fact]
    public async Task GoedkeurenKanAlleenNaIndienen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);
        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);

        var goed = await service.GoedkeurenAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, TeamBeslissingenService.Finance);

        Assert.Equal(OnderdeelUitkomst.Ongeldig, goed.Uitkomst);
        Assert.Equal(OnderdeelStatus.Concept, db.beslissingen.Single().FinanceStatus);
    }

    [Fact]
    public async Task TerugsturenZonderReden_WordtGeweigerd()
    {
        var db = MaakDb();
        var service = await FinanceIngediend(db);

        var terug = await service.TerugsturenAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, TeamBeslissingenService.Finance, "  ");

        Assert.Equal(OnderdeelUitkomst.Ongeldig, terug.Uitkomst);
        Assert.Equal(OnderdeelStatus.Ingediend, db.beslissingen.Single().FinanceStatus);
    }

    [Fact]
    public async Task NaTerugsturen_KanFinanceWeerOpslaanEnOpnieuwIndienen()
    {
        var db = MaakDb();
        var service = await FinanceIngediend(db);

        await service.TerugsturenAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, TeamBeslissingenService.Finance, "Prijs is te hoog");
        var rij = db.beslissingen.Single();
        Assert.Equal(OnderdeelStatus.Teruggestuurd, rij.FinanceStatus);
        Assert.Equal("Prijs is te hoog", rij.FinanceReden);

        var opslaan = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(45), AltijdGoed);
        var indienen = await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);

        Assert.Equal(OnderdeelUitkomst.Gelukt, opslaan.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.Gelukt, indienen.Uitkomst);
        Assert.Equal(45m, rij.Kamerprijs);
        Assert.Equal(OnderdeelStatus.Ingediend, rij.FinanceStatus);
        Assert.Null(rij.FinanceReden); // de oude reden is afgehandeld
    }

    [Fact]
    public async Task ManagerSlaatNotitieOp_OokAlsNogNiemandIetsHeeftOpgeslagen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);

        var resultaat = await service.SlaNotitieOpAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, "Deze ronde: duurzaam investeren");
        var team = await service.GetVoorTeamAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager);

        Assert.Equal(OnderdeelUitkomst.Gelukt, resultaat.Uitkomst);
        Assert.Equal("Deze ronde: duurzaam investeren", team.ManagerNotitie);
        // De rij is aangemaakt met de standaardkeuzes; beide onderdelen staan nog op Concept
        Assert.Equal(OnderdeelStatus.Concept, team.FinanceStatus);
        Assert.Equal(45m, team.Beslissing!.Kamerprijs);
    }

    [Fact]
    public async Task GetVoorTeam_ToontStatusEnWatJeMagBewerken()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);
        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);
        await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);

        var manager = await service.GetVoorTeamAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager);

        Assert.Equal(OnderdeelStatus.Ingediend, manager.FinanceStatus);
        Assert.Equal(OnderdeelStatus.Concept, manager.PeopleStatus);
        Assert.Equal([TeamRollen.People], manager.MagBewerken); // People ontbreekt, dus de manager mag dat
        Assert.Equal(2, manager.Teamleden.Count);
        Assert.Equal(50m, manager.Beslissing!.Kamerprijs);
    }

    // ---- Stap 5: extra beslissing per rol ----

    [Fact]
    public async Task ExtraBeslissingen_WordenPerOnderdeelOpgeslagen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service);
        var finance = FinanceKeuze(); finance.Energiecontract = "Groen";
        var people = PeopleKeuze(); people.Gastenprogramma = "Welkomstpakket";

        await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, finance, AltijdGoed);
        await service.SlaPeopleOpAsync(Competitie, "beach", Ronde, TeamRollen.People, people, AltijdGoed);

        var rij = Assert.Single(db.beslissingen);
        Assert.Equal("Groen", rij.Energiecontract);
        Assert.Equal("Welkomstpakket", rij.Gastenprogramma);
        Assert.Equal("50/50", rij.BudgetVerdeling);
    }

    // ---- Budget vrijgeven door de Resort manager ----

    [Fact]
    public async Task ManagerGeeftBudgetVrij_EnGetGeeftDeDelen()
    {
        var db = MaakDb();
        db.TeamStanden.Single().Budget = 2000;
        db.SaveChanges();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        var voor = await service.GetVoorTeamAsync(Competitie, "beach", Ronde, TeamRollen.Finance);
        var resultaat = await service.GeefBudgetVrijAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, "70/30", AltijdGoed);
        var na = await service.GetVoorTeamAsync(Competitie, "beach", Ronde, TeamRollen.Finance);

        Assert.False(voor.BudgetVrijgegeven);
        Assert.Equal(OnderdeelUitkomst.Gelukt, resultaat.Uitkomst);
        Assert.True(na.BudgetVrijgegeven);
        Assert.Equal("70/30", Assert.Single(db.beslissingen).BudgetVerdeling);
        Assert.Equal(2000m, na.Budget);
        Assert.Equal(1400m, na.FinanceDeel);
        Assert.Equal(600m, na.PeopleDeel);
    }

    [Fact]
    public async Task VoorHetVrijgeven_KunnenFinanceEnPeopleNietOpslaanOfIndienen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        var finance = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);
        var people = await service.SlaPeopleOpAsync(Competitie, "beach", Ronde, TeamRollen.People, PeopleKeuze(), AltijdGoed);
        var indienen = await service.IndienenAsync(Competitie, "beach", Ronde, TeamRollen.Finance, TeamBeslissingenService.Finance);

        Assert.Equal(OnderdeelUitkomst.WachtOpBudget, finance.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.WachtOpBudget, people.Uitkomst);
        Assert.Equal(OnderdeelUitkomst.WachtOpBudget, indienen.Uitkomst);
        Assert.Empty(db.beslissingen);

        // Na het vrijgeven lukt het wel
        await Vrijgeven(service);
        var daarna = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);
        Assert.Equal(OnderdeelUitkomst.Gelukt, daarna.Uitkomst);
    }

    [Fact]
    public async Task NaHetVrijgeven_LigtDeVerdelingVast()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);
        await Vrijgeven(service, "70/30");

        var tweede = await service.GeefBudgetVrijAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, "30/70", AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.AlIngediend, tweede.Uitkomst);
        db.ChangeTracker.Clear();
        Assert.Equal("70/30", Assert.Single(db.beslissingen).BudgetVerdeling);
    }

    [Theory]
    [InlineData(TeamRollen.Finance)]
    [InlineData(TeamRollen.People)]
    public async Task AlleenDeManagerMagHetBudgetVrijgeven(string rol)
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        var resultaat = await service.GeefBudgetVrijAsync(Competitie, "beach", Ronde, rol, "70/30", AltijdGoed);

        Assert.Equal(OnderdeelUitkomst.Verboden, resultaat.Uitkomst);
        Assert.Empty(db.beslissingen);
    }

    [Fact]
    public async Task TeamZonderManager_KanMeteenOpslaanMetVijftigVijftig()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        var resultaat = await service.SlaFinanceOpAsync(Competitie, "beach", Ronde, TeamRollen.Finance, FinanceKeuze(), AltijdGoed);
        var overzicht = await service.GetVoorTeamAsync(Competitie, "beach", Ronde, TeamRollen.Finance);

        Assert.Equal(OnderdeelUitkomst.Gelukt, resultaat.Uitkomst);
        Assert.True(overzicht.BudgetVrijgegeven);
        Assert.Equal("50/50", overzicht.BudgetVerdeling);
    }

    [Fact]
    public async Task VrijgevenDatNietPast_WordtNietOpgeslagen()
    {
        var db = MaakDb();
        Spelers(db, TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People);
        var service = new TeamBeslissingenService(db);

        // De controle (in het echt SimulatieService.ValideerAsync) keurt af, bijv. geen actieve ronde
        var resultaat = await service.GeefBudgetVrijAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, "30/70",
            _ => Task.FromResult<string?>("Er is geen actieve ronde voor jouw team."));

        Assert.Equal(OnderdeelUitkomst.Ongeldig, resultaat.Uitkomst);
        Assert.Empty(db.beslissingen);
    }

    // De manager geeft het budget vrij, zodat Finance en People kunnen opslaan
    private static async Task Vrijgeven(TeamBeslissingenService service, string verdeling = "50/50")
    {
        var resultaat = await service.GeefBudgetVrijAsync(Competitie, "beach", Ronde, TeamRollen.ResortManager, verdeling, AltijdGoed);
        Assert.Equal(OnderdeelUitkomst.Gelukt, resultaat.Uitkomst);
    }
}
