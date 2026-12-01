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

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, roles));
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

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, roles));
    }

    // GET /api/auth/teams: per resorttype hoeveel spelers er al in zitten
    private static async Task<IResult> GetTeams(UserManager<User> userManager)
    {
        var teams = new List<TeamBezettingResponse>();

        foreach (var resortType in Spelopties.ResortTypes)
        {
            var aantal = await userManager.Users.CountAsync(u => u.Team == resortType);

            teams.Add(new TeamBezettingResponse(
                resortType,
                aantal,
                Spelopties.SpelersPerTeam,
                aantal >= Spelopties.SpelersPerTeam));
        }

        return Results.Ok(teams);
    }

    // PUT /api/auth/team: de ingelogde speler kiest een team.
    // Dat mag maar één keer, en alleen als het team nog niet vol is.
    private static async Task<IResult> KiesTeam(
        TeamKiezenRequest request, ClaimsPrincipal principal, UserManager<User> userManager)
    {
        var user = await userManager.GetUserAsync(principal);

        if (user is null)
        {
            return Results.Unauthorized();
        }

        if (!string.IsNullOrEmpty(user.Team))
        {
            return Results.Conflict(new { message = "Je zit al in een team." });
        }

        var aantal = await userManager.Users.CountAsync(u => u.Team == request.Team);

        if (aantal >= Spelopties.SpelersPerTeam)
        {
            return Results.Conflict(new { message = "Dit team is vol. Kies een ander team." });
        }

        user.Team = request.Team;
        await userManager.UpdateAsync(user);

        var roles = await userManager.GetRolesAsync(user);

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, roles));
    }

    // POST /api/auth/logout: uitloggen (cookie verwijderen)
    private static async Task<IResult> Logout(SignInManager<User> signInManager)
    {
        await signInManager.SignOutAsync();
        return Results.NoContent();
    }
}