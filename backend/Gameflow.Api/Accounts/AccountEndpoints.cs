using System.Security.Claims;
using Gameflow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Accounts;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccounts(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Accounts");

        group.MapPost("/signup", Signup)
            .Produces<AccountResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/me", Me)
            .RequireAuthorization()
            .Produces<AccountResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        // Startscherm: welke teams zijn er nog vrij?
        group.MapGet("/teams", GetTeams)
            .RequireAuthorization()
            .Produces<List<TeamBezettingResponse>>(StatusCodes.Status200OK);

        // Startscherm: een speler kiest zijn team
        group.MapPut("/team", KiesTeam)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Speler))
            .Produces<AccountResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status409Conflict);

        // Host: de spelbegeleider ziet alle spelers en hun team
        group.MapGet("/spelers", GetSpelers)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Spelbegeleider))
            .Produces<List<SpelerResponse>>(StatusCodes.Status200OK);

        // Host: de spelbegeleider haalt een speler uit zijn team
        group.MapDelete("/spelers/{id}/team", VerwijderUitTeam)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Spelbegeleider))
            .Produces<SpelerResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/logout", Logout)
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }

    // POST /api/auth/signup: registreren met gebruikersnaam.
    // Het team blijft leeg ("") tot de speler er een kiest op het startscherm.
    private static async Task<IResult> Signup(SignupRequest request, UserManager<User> userManager)
    {
        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.Username.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            return Results.ValidationProblem(errors);
        }

        // Iedereen die zich zelf registreert is een speler
        await userManager.AddToRoleAsync(user, Roles.Speler);

        var roles = await userManager.GetRolesAsync(user);

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, user.TeamRol, roles));
    }

    // GET /api/auth/me: wie is er nu ingelogd?
    private static async Task<IResult> Me(ClaimsPrincipal principal, UserManager<User> userManager)
    {
        var user = await userManager.GetUserAsync(principal);

        if (user is null)
        {
            return Results.Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(user);

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, user.TeamRol, roles));
    }

    // GET /api/auth/teams: per resorttype hoeveel spelers er al in zitten en welke rollen al gekozen zijn
    private static async Task<IResult> GetTeams(UserManager<User> userManager)
    {
        var teams = new List<TeamBezettingResponse>();

        foreach (var resortType in Spelopties.ResortTypes)
        {
            var aantal = await userManager.Users.CountAsync(u => u.Team == resortType);

            var bezetteRollen = await userManager.Users
                .Where(u => u.Team == resortType && u.TeamRol != "")
                .Select(u => u.TeamRol)
                .ToListAsync();

            teams.Add(new TeamBezettingResponse(
                resortType,
                aantal,
                Spelopties.SpelersPerTeam,
                aantal >= Spelopties.SpelersPerTeam,
                bezetteRollen));
        }

        return Results.Ok(teams);
    }

    // PUT /api/auth/team: de ingelogde speler kiest een team en een rol.
    // Dat mag maar één keer, alleen als het team nog niet vol is,
    // en elke rol mag maar één keer per team voorkomen.
    // Public, zodat de tests deze echte methode kunnen aanroepen.
    public static async Task<IResult> KiesTeam(
        TeamKiezenRequest request, ClaimsPrincipal principal, UserManager<User> userManager)
    {
        var user = await userManager.GetUserAsync(principal);

        if (user is null)
        {
            return Results.Unauthorized();
        }

        var heeftTeam = !string.IsNullOrEmpty(user.Team);

        // Team en rol zijn al gekozen: dat ligt vast
        if (heeftTeam && !string.IsNullOrEmpty(user.TeamRol))
        {
            return Results.Conflict(new { message = "Je zit al in een team." });
        }

        // Spelers van vóór de teamrollen hebben wel een team maar nog geen rol:
        // die mogen alleen nog een rol kiezen in hun eigen team
        if (heeftTeam && user.Team != request.Team)
        {
            return Results.Conflict(new { message = "Je zit al in een ander team. Kies een rol in je eigen team." });
        }

        // Zit de speler al in dit team, dan telt hij zelf niet mee
        if (!heeftTeam)
        {
            var aantal = await userManager.Users.CountAsync(u => u.Team == request.Team);

            if (aantal >= Spelopties.SpelersPerTeam)
            {
                return Results.Conflict(new { message = "Dit team is vol. Kies een ander team." });
            }
        }

        // Elke rol één keer per team
        var rolBezet = await userManager.Users.AnyAsync(u =>
            u.Team == request.Team && u.TeamRol == request.TeamRol && u.Id != user.Id);

        if (rolBezet)
        {
            return Results.Conflict(new { message = "Deze rol is in dit team al gekozen. Kies een andere rol." });
        }

        user.Team = request.Team;
        user.TeamRol = request.TeamRol;
        await userManager.UpdateAsync(user);

        var roles = await userManager.GetRolesAsync(user);

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, user.TeamRol, roles));
    }

    // GET /api/auth/spelers: alle spelers, gesorteerd op team en naam
    private static async Task<IResult> GetSpelers(UserManager<User> userManager)
    {
        var spelers = await userManager.GetUsersInRoleAsync(Roles.Speler);

        var lijst = spelers
            .OrderBy(s => s.Team)
            .ThenBy(s => s.DisplayName)
            .Select(s => new SpelerResponse(s.Id, s.DisplayName, s.Email!, s.Team, s.TeamRol))
            .ToList();

        return Results.Ok(lijst);
    }

    // DELETE /api/auth/spelers/{id}/team: speler uit zijn team halen.
    // Het account blijft bestaan; bij de volgende login kiest hij opnieuw een team en een rol.
    private static async Task<IResult> VerwijderUitTeam(string id, UserManager<User> userManager)
    {
        var speler = await userManager.FindByIdAsync(id);

        if (speler is null || !await userManager.IsInRoleAsync(speler, Roles.Speler))
        {
            return Results.NotFound(new { message = "Deze speler bestaat niet." });
        }

        speler.Team = "";
        speler.TeamRol = "";
        await userManager.UpdateAsync(speler);

        return Results.Ok(new SpelerResponse(speler.Id, speler.DisplayName, speler.Email!, speler.Team, speler.TeamRol));
    }

    // POST /api/auth/logout: uitloggen (cookie verwijderen)
    private static async Task<IResult> Logout(SignInManager<User> signInManager)
    {
        await signInManager.SignOutAsync();
        return Results.NoContent();
    }
}