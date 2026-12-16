using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/spelstatus")]
public class SpelstatusController(UserManager<User> userManager, SimulatieService simulatie, GameflowDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetSpelstatus([FromQuery] int? competitieId, CancellationToken ct)
    {
        using var slot = await RondeSlot.NeemAsync(ct);
        var gebruiker = await userManager.GetUserAsync(User);
        if (gebruiker is null) return Unauthorized();

        bool isSpelbegeleider = User.IsInRole(Roles.Spelbegeleider);
        Competitie? competitie;
        Team? team = null;

        if (isSpelbegeleider)
        {
            // De begeleider kan de status van de geselecteerde competitie opvragen.
            competitie = competitieId.HasValue
                ? await db.Competities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == competitieId, ct)
                : await Spelronde.NieuwsteCompetitieAsync(db, ct);
            if (competitieId.HasValue && competitie is null) return NotFound();
        }
        else
        {
            if (!User.IsInRole(Roles.Speler)) return Forbid();
            // Een speler gebruikt zijn eigen resorttype, nooit een team uit de URL.
            competitie = await Spelronde.VindCompetitieVoorTeamAsync(db, gebruiker.Team, ct);
            if (competitie is not null)
            {
                team = await db.Teams.AsNoTracking().FirstOrDefaultAsync(t =>
                    t.CompetitieId == competitie.Id && t.ResortType == gebruiker.Team, ct);
            }
        }

        var nu = DateTime.UtcNow;
        if (competitie is null)
        {
            return Ok(new { IsSpelbegeleider = isSpelbegeleider, Status = "Geen competitie", ServerTijdUtc = nu });
        }

        var rondes = await db.Rondes.AsNoTracking()
            .Where(r => r.CompetitieId == competitie.Id)
            .OrderBy(r => r.Nummer).ToListAsync(ct);
        var ronde = rondes.LastOrDefault(r => r.GestartOpUtc.HasValue);
        DateTime? eindtijd = ronde?.GestartOpUtc?.AddMinutes(ronde.DuurMinuten);
        string status = "Wachten";
        if (ronde is not null && eindtijd.HasValue)
        {
            if (nu < eindtijd.Value) status = "Actief";
            else
            {
                await simulatie.VerwerkAfgelopenRondesAsync(competitie.Id, ct);
                status = ronde.Nummer == rondes.Count ? "Voltooid" : "Afgelopen";
            }
        }

        return Ok(new
        {
            IsSpelbegeleider = isSpelbegeleider,
            CompetitieId = competitie.Id,
            CompetitieNaam = competitie.Naam,
            TeamId = team?.Id,
            TeamNaam = team?.Naam,
            RondeNummer = ronde?.Nummer ?? 0,
            TotaalRondes = rondes.Count,
            Status = status,
            EindtijdUtc = eindtijd,
            ServerTijdUtc = nu,
            Rondes = isSpelbegeleider ? rondes : null
        });
    }
}