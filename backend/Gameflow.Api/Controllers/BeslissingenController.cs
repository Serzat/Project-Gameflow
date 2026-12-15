using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Gameflow.Api.Accounts;
using Gameflow.Api.Models;
using Gameflow.Api.Services;
using Gameflow.Api.Dtos;
using Gameflow.Api.Data;
using Microsoft.EntityFrameworkCore;
namespace Gameflow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BeslissingenController : ControllerBase {

    private readonly BeslissingenService _service;
    private readonly UserManager<User> _userManager;
    private readonly GameflowDb _db;
    private readonly SimulatieService _simulatie;

    public BeslissingenController(BeslissingenService service, UserManager<User> userManager, GameflowDb db, SimulatieService simulatie) {
        _service = service;
        _userManager = userManager;
        _db = db;
        _simulatie = simulatie;
    }

    // Spelers slaan hun beslissingen niet meer hier op, maar per onderdeel en per rol
    // via TeamBeslissingenController (/api/teambeslissingen). De oude POST sloeg de hele
    // rij op zonder rolcontrole, waardoor teamleden elkaars keuzes konden overschrijven.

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
        using var slot = await RondeSlot.NeemAsync();
        var rij = await _db.beslissingen.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (rij is null) return NotFound();
        if (!await _simulatie.ActiefAsync(rij.CompetitieId, rij.RondeNummer)) return BadRequest(new { message = "Deze ronde is gesloten." });
        var confirm = await _service.DeleteData(id);

        if (!confirm) {
            return  NotFound();
        }

        return Ok(new { message = "Rij verwijderd." });
    }
}