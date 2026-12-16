using System.Security.Claims;
using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameflowTests;

// Tests voor het kiezen van een team en een rol op het startscherm.
// We roepen de echte methode AccountsController.KiesTeam aan, geen kopie.
public class TeamRolTests
{
    private static async Task<(UserManager<User> UserManager, SignInManager<User> SignInManager)> MaakManagers()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddDbContext<GameflowDb>(o => o.UseInMemoryDatabase($"TeamRolDb_{Guid.NewGuid()}"));

        services.AddIdentity<User, IdentityRole>()
            .AddEntityFrameworkStores<GameflowDb>();

        var sp = services.BuildServiceProvider().CreateScope().ServiceProvider;
        await sp.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(Roles.Speler));

        return (
            sp.GetRequiredService<UserManager<User>>(),
            sp.GetRequiredService<SignInManager<User>>()
        );
    }

    private static AccountsController MaakController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ClaimsPrincipal principal)
    {
        return new AccountsController(userManager, signInManager)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };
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

    private static void AssertConflict(IActionResult resultaat)
    {
        var conflict = Assert.IsType<ConflictObjectResult>(resultaat);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    private static TeamKiezenRequest Kies(string team, string rol) =>
        new() { Team = team, TeamRol = rol };

    [Fact]
    public async Task SpelerKiestTeamEnRol_WordtOpgeslagen()
    {
        var (userManager, signInManager) = await MaakManagers();
        var (user, principal) = await MaakSpeler(userManager, "anna");
        var controller = MaakController(userManager, signInManager, principal);

        var resultaat = await controller.KiesTeam(Kies("beach", TeamRollen.Finance));

        var ok = Assert.IsType<OkObjectResult>(resultaat);
        var account = Assert.IsType<AccountResponse>(ok.Value);
        Assert.Equal("beach", account.Team);
        Assert.Equal(TeamRollen.Finance, account.TeamRol);

        var opgeslagen = await userManager.FindByIdAsync(user.Id);
        Assert.Equal("beach", opgeslagen!.Team);
        Assert.Equal(TeamRollen.Finance, opgeslagen.TeamRol);
    }

    [Fact]
    public async Task ZelfdeRolInZelfdeTeam_GeeftConflict()
    {
        var (userManager, signInManager) = await MaakManagers();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        var (bram, principal) = await MaakSpeler(userManager, "bram");
        var controller = MaakController(userManager, signInManager, principal);

        var resultaat = await controller.KiesTeam(Kies("beach", TeamRollen.ResortManager));

        AssertConflict(resultaat);
        var opgeslagen = await userManager.FindByIdAsync(bram.Id);
        Assert.Equal("", opgeslagen!.Team);
        Assert.Equal("", opgeslagen.TeamRol);
    }

    [Fact]
    public async Task ZelfdeRolInAnderTeam_MagWel()
    {
        // De regel "elke rol één keer" geldt per team, niet over alle teams heen
        var (userManager, signInManager) = await MaakManagers();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        var (_, principal) = await MaakSpeler(userManager, "bram");
        var controller = MaakController(userManager, signInManager, principal);

        var resultaat = await controller.KiesTeam(Kies("winter", TeamRollen.ResortManager));

        var ok = Assert.IsType<OkObjectResult>(resultaat);
        Assert.IsType<AccountResponse>(ok.Value);
    }

    [Fact]
    public async Task SpelerMetTeamEnRol_KanNietOpnieuwKiezen()
    {
        var (userManager, signInManager) = await MaakManagers();
        var (_, principal) = await MaakSpeler(userManager, "anna", "beach", TeamRollen.People);
        var controller = MaakController(userManager, signInManager, principal);

        var resultaat = await controller.KiesTeam(Kies("winter", TeamRollen.Finance));

        AssertConflict(resultaat);
    }

    [Fact]
    public async Task SpelerMetTeamZonderRol_KiestRolInEigenTeam()
    {
        // Spelers van vóór de teamrollen: team "beach", nog geen rol.
        // Een rol in het eigen team mag (ook al is het team vol), een ander team niet.
        var (userManager, signInManager) = await MaakManagers();
        await MaakSpeler(userManager, "anna", "beach", TeamRollen.ResortManager);
        await MaakSpeler(userManager, "bram", "beach", TeamRollen.Finance);
        var (_, principal) = await MaakSpeler(userManager, "cleo", "beach");
        var controller = MaakController(userManager, signInManager, principal);

        var anderTeam = await controller.KiesTeam(Kies("winter", TeamRollen.People));
        AssertConflict(anderTeam);

        var eigenTeam = await controller.KiesTeam(Kies("beach", TeamRollen.People));
        var ok = Assert.IsType<OkObjectResult>(eigenTeam);
        var account = Assert.IsType<AccountResponse>(ok.Value);
        Assert.Equal(TeamRollen.People, account.TeamRol);
    }
}