using System.Security.Claims;
using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameflowTests;

// Tests voor het kiezen van een team en een rol op het startscherm.
// We roepen de echte methode AccountEndpoints.KiesTeam aan, geen kopie.
public class TeamRolTests
{
    private static async Task<UserManager<User>> MaakUserManager()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<GameflowDb>(o => o.UseInMemoryDatabase($"TeamRolDb_{Guid.NewGuid()}"));

        services.AddIdentity<User, IdentityRole>()
            .AddEntityFrameworkStores<GameflowDb>();

        var sp = services.BuildServiceProvider().CreateScope().ServiceProvider;
        await sp.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(Roles.Speler));

        return sp.GetRequiredService<UserManager<User>>();
    }

    // Maakt een speler aan en geeft de "ingelogde gebruiker" terug zoals ASP.NET die doorgeeft
    private static async Task<(User user, ClaimsPrincipal principal)> MaakSpeler(
        UserManager<User> userManager, string naam, string team = "", string teamRol = "")
    {
        var user = new User
        {
            UserName = $"{naam}@test.nl",
            Email = $"{naam}@test.nl",
            DisplayName = naam,
            Team = team,
            TeamRol = teamRol,
            CreatedAt = DateTime.UtcNow
        };
        await userManager.CreateAsync(user, "Wachtwoord123!");
        await userManager.AddToRoleAsync(user, Roles.Speler);

        // GetUserAsync zoekt de gebruiker op via de NameIdentifier-claim
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id)], "Test"));

        return (user, principal);
    }

    // Results.Conflict(new { message }) geeft een Conflict met een anoniem type,
    // daarom kijken we naar de statuscode in plaats van naar het exacte type.
    private static void AssertConflict(Microsoft.AspNetCore.Http.IResult resultaat)
    {
        var metStatus = Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.IStatusCodeHttpResult>(resultaat);
        Assert.Equal(409, metStatus.StatusCode);
    }

    private static TeamKiezenRequest Kies(string team, string rol) =>
        new() { Team = team, TeamRol = rol };

    [Fact]
    public async Task SpelerKiestTeamEnRol_WordtOpgeslagen()
    {
        var userManager = await MaakUserManager();
        var (user, principal) = await MaakSpeler(userManager, "anna");

        var resultaat = await AccountEndpoints.KiesTeam(Kies("beach", TeamRollen.Finance), principal, userManager);

        var ok = Assert.IsType<Ok<AccountResponse>>(resultaat);
        Assert.Equal("beach", ok.Value!.Team);
        Assert.Equal(TeamRollen.Finance, ok.Value.TeamRol);

        var opgeslagen = await userManager.FindByIdAsync(user.Id);
        Assert.Equal("beach", opgeslagen!.Team);
        Assert.Equal(TeamRollen.Finance, opgeslagen.TeamRol);
    }

    [Fact]
    public async Task ZelfdeRolInZelfdeTeam_GeeftConflict()
    {
        var userManager = await MaakUserManager();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        var (bram, principal) = await MaakSpeler(userManager, "bram");

        var resultaat = await AccountEndpoints.KiesTeam(Kies("beach", TeamRollen.ResortManager), principal, userManager);

        AssertConflict(resultaat);
        var opgeslagen = await userManager.FindByIdAsync(bram.Id);
        Assert.Equal("", opgeslagen!.Team);
        Assert.Equal("", opgeslagen.TeamRol);
    }

    [Fact]
    public async Task ZelfdeRolInAnderTeam_MagWel()
    {
        // De regel "elke rol één keer" geldt per team, niet over alle teams heen
        var userManager = await MaakUserManager();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        var (_, principal) = await MaakSpeler(userManager, "bram");

        var resultaat = await AccountEndpoints.KiesTeam(Kies("winter", TeamRollen.ResortManager), principal, userManager);

        Assert.IsType<Ok<AccountResponse>>(resultaat);
    }

    [Fact]
    public async Task SpelerMetTeamEnRol_KanNietOpnieuwKiezen()
    {
        var userManager = await MaakUserManager();
        var (_, principal) = await MaakSpeler(userManager, "anna", "beach", TeamRollen.People);

        var resultaat = await AccountEndpoints.KiesTeam(Kies("winter", TeamRollen.Finance), principal, userManager);

        AssertConflict(resultaat);
    }

    [Fact]
    public async Task SpelerMetTeamZonderRol_KiestRolInEigenTeam()
    {
        // Spelers van vóór de teamrollen: team "beach", nog geen rol.
        // Een rol in het eigen team mag (ook al is het team vol), een ander team niet.
        var userManager = await MaakUserManager();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        await MaakSpeler(userManager, "bram", "beach", TeamRollen.Finance);
        var (_, principal) = await MaakSpeler(userManager, "cleo", "beach");

        var anderTeam = await AccountEndpoints.KiesTeam(Kies("winter", TeamRollen.People), principal, userManager);
        AssertConflict(anderTeam);

        var eigenTeam = await AccountEndpoints.KiesTeam(Kies("beach", TeamRollen.People), principal, userManager);
        var ok = Assert.IsType<Ok<AccountResponse>>(eigenTeam);
        Assert.Equal(TeamRollen.People, ok.Value!.TeamRol);
    }
}
