using Gameflow.Api.Accounts;
using Gameflow.Api.Dtos;
using Gameflow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gameflow.Api.Controllers;

[ApiController]
[Route("api/startscherm")]
[Authorize]
public class StartschermController(IStartschermService startschermService, UserManager<User> userManager) : ControllerBase
{
    // GET /api/startscherm: de competitie en de teams met het aantal spelers
    [HttpGet]
    public async Task<ActionResult<StartschermResponse>> GetStartscherm(CancellationToken ct)
    {
        var gebruiker = await userManager.GetUserAsync(User);
        if (gebruiker is null)
        {
            return Unauthorized();
        }

        return await startschermService.GetStartschermAsync(gebruiker.Team, ct);
    }

    // POST /api/startscherm/deelnemen: de ingelogde speler kiest een team
    [HttpPost("deelnemen")]
    public async Task<IActionResult> Deelnemen([FromBody] DeelnemenVerzoek verzoek, CancellationToken ct)
    {
        var gebruiker = await userManager.GetUserAsync(User);
        if (gebruiker is null)
        {
            return Unauthorized();
        }

        var resultaat = await startschermService.NeemDeelAsync(gebruiker.Id, verzoek.Team, ct);

        return resultaat switch
        {
            DeelnameResultaat.Gelukt => Ok(new { team = verzoek.Team.Trim().ToLowerInvariant() }),
            DeelnameResultaat.OnbekendTeam => BadRequest("Dit team bestaat niet."),
            DeelnameResultaat.AlInTeam => BadRequest("Je zit al in een team."),
            DeelnameResultaat.TeamVol => Conflict("Dit team is vol."),
            _ => Unauthorized(),
        };
    }
}
