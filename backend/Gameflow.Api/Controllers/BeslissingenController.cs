using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Gameflow.Api.Accounts;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Gameflow.Api.Dtos;
namespace Gameflow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BeslissingenController : ControllerBase {

    private readonly BeslissingenService _service;
    private readonly UserManager<User> _userManager;

    public BeslissingenController(BeslissingenService service, UserManager<User> userManager) {
        _service = service;
        _userManager = userManager;
    }

    // POST /api/Beslissingen: een speler slaat de beslissingen van zijn team op.
    // Het team en de ronde komen uit de backend, niet uit de frontend.
    [HttpPost]
    [Authorize(Roles = Roles.Speler)]
    public async Task<IActionResult> PostBeslissingen([FromBody] BeslissingInputDto dto) {
        var speler = await _userManager.GetUserAsync(User);
        if (speler is null) {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(speler.Team)) {
            return BadRequest(new { message = "Je zit nog niet in een team. Kies eerst een team op het startscherm." });
        }

        var competitieId = await _service.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await _service.HuidigeRondeAsync(speler.Team);
        await _service.PostData(competitieId, speler.Team, ronde, dto);

        return Ok(new { message = "Beslissingen zijn opgeslagen.", team = speler.Team, ronde, competitieId });
    }

    // GET /api/Beslissingen?ronde=2: de begeleider ziet per team wat er in een ronde is ingediend.
    // Zonder ?competitieId= krijg je de nieuwste competitie.
    [HttpGet]
    [Authorize(Roles = Roles.Spelbegeleider)]
    public async Task<IActionResult> GetBeslissingen([FromQuery] int ronde = 1, [FromQuery] int? competitieId = null) {
        if (ronde < 1 || ronde > Spelopties.AantalRondes) {
            return BadRequest(new { message = $"Kies een ronde van 1 tot en met {Spelopties.AantalRondes}." });
        }

        var id = competitieId ?? await _service.NieuwsteCompetitieIdAsync();
        var overzicht = await _service.GetOverzichtAsync(id, ronde);
        return Ok(overzicht);
    }

    // DELETE /api/Beslissingen/5: alleen de spelbegeleider mag een rij weghalen
    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Spelbegeleider)]
    public async Task<IActionResult> DeleteBeslissingen(int id) {
        var confirm = await _service.DeleteData(id);

        if (!confirm) {
            return  NotFound();
        }

        return Ok(new { message = "Rij verwijderd." });
    }
}