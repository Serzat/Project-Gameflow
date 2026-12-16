using Gameflow.Api.Accounts;
using Gameflow.Api.Dtos;
using Gameflow.Api.Services;
using Gameflow.Api.Models;
using Gameflow.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gameflow.Api.Controllers;

[ApiController]
[Route("api/feedback")]
[Authorize]
public class FeedbackController(IFeedbackService feedbackService, UserManager<User> userManager, SimulatieService simulatie, GameflowDb db) : ControllerBase
{
    // GET /api/feedback: feedback over de laatste ronde van het team van de ingelogde speler
    [HttpGet]
    public async Task<ActionResult<FeedbackResponse>> GetFeedback(CancellationToken ct)
    {
        var gebruiker = await userManager.GetUserAsync(User);
        if (gebruiker is null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(gebruiker.Team))
        {
            return BadRequest("Je hoort nog niet bij een team.");
        }

        using var slot = await RondeSlot.NeemAsync(ct);
        var competitie = await Spelronde.VindCompetitieVoorTeamAsync(db, gebruiker.Team, ct);
        if (competitie is not null) await simulatie.VerwerkAfgelopenRondesAsync(competitie.Id, ct);
        var feedback = await feedbackService.GetFeedbackAsync(gebruiker.Team, ct);
        if (feedback is null)
        {
            return NotFound("Er is nog geen ronde berekend voor jouw resort.");
        }

        return feedback;
    }
}