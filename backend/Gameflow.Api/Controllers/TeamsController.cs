using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Gameflow.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Gameflow.Api.Models;
using Gameflow.Api.Data;

namespace Gameflow.Api.Controllers
{
    // Beveiliging: alleen de spelbegeleider mag de teams en startprofielen van een competitie opvragen
    [ApiController]
    [Authorize(Roles = Roles.Spelbegeleider)]
    [Route("api/competities/{competitieId}/teams")]
    public class TeamsController : ControllerBase
    {
        private readonly GameflowDb _db;

        public TeamsController(GameflowDb db)
        {
            _db = db;
        }

        // Get all teams from a competition
        [HttpGet]
        public async Task<IActionResult> GetTeams(int competitieId, CancellationToken ct)
        {
            bool bestaat = await _db.Competities.AnyAsync(c => c.Id == competitieId, ct);

            if (!bestaat)
            {
                return NotFound("De competitie bestaat niet.");
            }

            // Include: laad het startprofiel mee, zodat Startwaarden gevuld is
            var teams = await _db.Teams
                .AsNoTracking()
                .Include(t => t.Startprofiel)
                .Where(t => t.CompetitieId == competitieId)
                .OrderBy(t => t.Id)
                .ToListAsync(ct);

            return Ok(teams);
        }

        // Get the starting profile of a team
        [HttpGet("{teamId}/startprofiel")]
        public async Task<IActionResult> GetTeamStartprofiel(
            int competitieId, int teamId, CancellationToken ct)
        {
            // Check if the competition exists
            bool bestaat = await _db.Competities.AnyAsync(c => c.Id == competitieId, ct);

            if (!bestaat)
            {
                return NotFound("De competitie bestaat niet.");
            }

            // Find the team in the selected competition
            var team = await _db.Teams
                .AsNoTracking()
                .Include(t => t.Startprofiel)
                .FirstOrDefaultAsync(t =>
                    t.Id == teamId &&
                    t.CompetitieId == competitieId, ct);

            if (team == null)
            {
                return NotFound("Het team bestaat niet.");
            }

            // The starting values come from the linked starting profile
            if (team.Startwaarden == null)
            {
                return BadRequest(
                    "Dit team heeft nog geen startwaarden.");
            }

            // Return the team and its starting profile
            return Ok(new
            {
                TeamId = team.Id,
                TeamNaam = team.Naam,
                team.ResortType,
                Startprofiel = team.Startwaarden
            });
        }
    }
}