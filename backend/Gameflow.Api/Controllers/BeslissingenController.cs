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

    // POST /api/Beslissingen: een speler slaat de beslissingen van zijn team op.
    // Het team en de ronde komen uit de backend, niet uit de frontend.
    [HttpPost]
    [Authorize(Roles = Roles.Speler)]
    public async Task<IActionResult> PostBeslissingen([FromBody] BeslissingInputDto dto, CancellationToken ct) {
        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await _userManager.GetUserAsync(User);
        if (speler is null) {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(speler.Team)) {
            return BadRequest(new { message = "Je zit nog niet in een team. Kies eerst een team op het startscherm." });
        }

        var competitieId = await _service.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await _service.HuidigeRondeAsync(speler.Team);
        var vorigeKeuze = await _db.beslissingen.AsNoTracking().FirstOrDefaultAsync(b => b.CompetitieId == competitieId && b.ResortType == speler.Team && b.RondeNummer == ronde, ct);
        var keuze = new Beslissingen {
            Kamerprijs = dto.Kamerprijs, MarketingBudget = dto.MarketingBudget, MarketingFocus = dto.MarketingFocus,
            AantalMedewerkers = dto.AantalMedewerkers, TypeInvestering = dto.TypeInvestering,
            DuurzaamheidMaatregel = dto.DuurzaamheidMaatregel, OnderhoudsNiveau = dto.OnderhoudsNiveau,
            DoelGroep = vorigeKeuze?.DoelGroep, MarketingKanaal = vorigeKeuze?.MarketingKanaal,
            PersoneelTraining = vorigeKeuze?.PersoneelTraining, Korting = vorigeKeuze?.Korting
        };
        var fout = await _simulatie.ValideerAsync(competitieId, speler.Team, ronde, keuze, ct);
        if (fout is not null) return BadRequest(new { message = fout });
        dto.InvesteringKosten = keuze.InvesteringKosten;
        dto.DuurzaamheidKosten = keuze.DuurzaamheidKosten;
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