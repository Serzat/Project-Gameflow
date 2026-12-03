using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Gameflow.Api.Accounts;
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

        var ronde = await _service.HuidigeRondeAsync(speler.Team);
        await _service.PostData(speler.Team, ronde, dto);

        return Ok(new { message = "Beslissingen zijn opgeslagen.", team = speler.Team, ronde });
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