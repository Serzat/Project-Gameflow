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
        
        await _userManager.AddToRoleAsync(user, Roles.Speler);

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(MapToAccountResponse(user, roles));
    }
    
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
    
    [HttpGet("teams")]
    [Authorize]
    [ProducesResponseType(typeof(List<TeamBezettingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTeams()
    {
        var teams = new List<TeamBezettingResponse>();

        foreach (var resortType in Spelopties.ResortTypes)
        {
            var aantal = await _userManager.Users.CountAsync(u => u.Team == resortType);

            teams.Add(new TeamBezettingResponse
            {
                ResortType = resortType,
                AantalSpelers = aantal,
                Maximum = Spelopties.SpelersPerTeam,
                Vol = aantal >= Spelopties.SpelersPerTeam
            });
        }

        return Ok(teams);
    }
    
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

        if (!string.IsNullOrEmpty(user.Team))
        {
            return Conflict(new { message = "Je zit al in een team." });
        }

        var aantal = await _userManager.Users.CountAsync(u => u.Team == request.Team);

        if (aantal >= Spelopties.SpelersPerTeam)
        {
            return Conflict(new { message = "Dit team is vol. Kies een ander team." });
        }

        user.Team = request.Team;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(MapToAccountResponse(user, roles));
    }
    
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    private static AccountResponse MapToAccountResponse(User user, IList<string> roles)
    {
        return new AccountResponse
        {
            Id = user.Id,
            Username = user.DisplayName,
            Email = user.Email!,
            Team = user.Team,
            Roles = roles
        };
    }
}