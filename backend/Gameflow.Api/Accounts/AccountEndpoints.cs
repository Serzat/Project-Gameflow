using Gameflow.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Accounts;

[ApiController]
[Route("api/auth")]
[Tags("Accounts")]
public class AccountsController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;

    public AccountsController(UserManager<User> userManager, SignInManager<User> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST /api/auth/signup: registreren met gebruikersnaam.
    // Het team blijft leeg ("") tot de speler er een kiest op het startscherm.
    [HttpPost("signup")]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Signup([FromBody] SignupRequest request)
    {
        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.Username.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        // Iedereen die zich zelf registreert is een speler
        await _userManager.AddToRoleAsync(user, Roles.Speler);

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(MapToAccountResponse(user, roles));
    }

    // GET /api/auth/me: wie is er nu ingelogd?
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(MapToAccountResponse(user, roles));
    }

    // GET /api/auth/teams: per resorttype hoeveel spelers er al in zitten en welke rollen al gekozen zijn
    [HttpGet("teams")]
    [Authorize]
    [ProducesResponseType(typeof(List<TeamBezettingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTeams()
    {
        var teams = new List<TeamBezettingResponse>();

        foreach (var resortType in Spelopties.ResortTypes)
        {
            var aantal = await _userManager.Users.CountAsync(u => u.Team == resortType);

            var bezetteRollen = await _userManager.Users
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

        return Ok(teams);
    }

    // PUT /api/auth/team: de ingelogde speler kiest een team en een rol.
    // Dat mag maar één keer, alleen als het team nog niet vol is,
    // en elke rol mag maar één keer per team voorkomen.
    [HttpPut("team")]
    [Authorize(Roles = Roles.Speler)]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> KiesTeam([FromBody] TeamKiezenRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        var heeftTeam = !string.IsNullOrEmpty(user.Team);

        // Team en rol zijn al gekozen: dat ligt vast
        if (heeftTeam && !string.IsNullOrEmpty(user.TeamRol))
        {
            return Conflict(new { message = "Je zit al in een team." });
        }

        // Spelers van vóór de teamrollen hebben wel een team maar nog geen rol:
        // die mogen alleen nog een rol kiezen in hun eigen team
        if (heeftTeam && user.Team != request.Team)
        {
            return Conflict(new { message = "Je zit al in een ander team. Kies een rol in je eigen team." });
        }

        // Zit de speler al in dit team, dan telt hij zelf niet mee
        if (!heeftTeam)
        {
            var aantal = await _userManager.Users.CountAsync(u => u.Team == request.Team);

            if (aantal >= Spelopties.SpelersPerTeam)
            {
                return Conflict(new { message = "Dit team is vol. Kies een ander team." });
            }
        }

        // Elke rol één keer per team
        var rolBezet = await _userManager.Users.AnyAsync(u =>
            u.Team == request.Team && u.TeamRol == request.TeamRol && u.Id != user.Id);

        if (rolBezet)
        {
            return Conflict(new { message = "Deze rol is in dit team al gekozen. Kies een andere rol." });
        }

        user.Team = request.Team;
        user.TeamRol = request.TeamRol;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(MapToAccountResponse(user, roles));
    }

    // GET /api/auth/spelers: alle spelers, gesorteerd op team en naam
    [HttpGet("spelers")]
    [Authorize(Roles = Roles.Spelbegeleider)]
    [ProducesResponseType(typeof(List<SpelerResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpelers()
    {
        var spelers = await _userManager.GetUsersInRoleAsync(Roles.Speler);

        var lijst = spelers
            .OrderBy(s => s.Team)
            .ThenBy(s => s.DisplayName)
            .Select(MapToSpelerResponse)
            .ToList();

        return Ok(lijst);
    }

    // DELETE /api/auth/spelers/{id}/team: speler uit zijn team halen.
    // Het account blijft bestaan; bij de volgende login kiest hij opnieuw een team en een rol.
    [HttpDelete("spelers/{id}/team")]
    [Authorize(Roles = Roles.Spelbegeleider)]
    [ProducesResponseType(typeof(SpelerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerwijderUitTeam(string id)
    {
        var speler = await _userManager.FindByIdAsync(id);

        if (speler is null || !await _userManager.IsInRoleAsync(speler, Roles.Speler))
        {
            return NotFound(new { message = "Deze speler bestaat niet." });
        }

        speler.Team = "";
        speler.TeamRol = "";
        await _userManager.UpdateAsync(speler);

        return Ok(MapToSpelerResponse(speler));
    }

    // POST /api/auth/logout: uitloggen (cookie verwijderen)
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    private static AccountResponse MapToAccountResponse(User user, IList<string> roles) =>
        new(user.Id, user.DisplayName, user.Email!, user.Team, user.TeamRol, roles);

    private static SpelerResponse MapToSpelerResponse(User speler) =>
        new(speler.Id, speler.DisplayName, speler.Email!, speler.Team, speler.TeamRol);
}