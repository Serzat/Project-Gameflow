using Gameflow.Api.Accounts;
using Gameflow.Api.Dtos;
using Gameflow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gameflow.Api.Controllers;

// Beslissingen per onderdeel en per rol (stap 2 van de teamrollen).
// Team, rol en ronde komen uit de backend, nooit uit de frontend.
[ApiController]
[Route("api/teambeslissingen")]
[Authorize(Roles = Roles.Speler)]
public class TeamBeslissingenController(
    TeamBeslissingenService service,
    BeslissingenService beslissingenService,
    SimulatieService simulatie,
    UserManager<User> userManager) : ControllerBase
{
    // GET /api/teambeslissingen: de keuzes en statussen van mijn team in de huidige ronde
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        return Ok(await service.GetVoorTeamAsync(competitieId, speler.Team, ronde, speler.TeamRol));
    }

    // PUT /api/teambeslissingen/finance: Finance & Operations slaat op als concept
    [HttpPut("finance")]
    public async Task<IActionResult> SlaFinanceOp([FromBody] FinanceInputDto dto, CancellationToken ct)
    {
        // Zelfde slot als de rondeverwerking en de andere beslissingen:
        // zo kunnen twee teamleden niet tegelijk dezelfde rij opslaan
        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        var resultaat = await service.SlaFinanceOpAsync(competitieId, speler.Team, ronde, speler.TeamRol, dto,
            rij => simulatie.ValideerAsync(competitieId, speler.Team, ronde, rij, ct));

        return NaarHttp(resultaat);
    }

    // PUT /api/teambeslissingen/people: People & Experience slaat op als concept
    [HttpPut("people")]
    public async Task<IActionResult> SlaPeopleOp([FromBody] PeopleInputDto dto, CancellationToken ct)
    {
        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        var resultaat = await service.SlaPeopleOpAsync(competitieId, speler.Team, ronde, speler.TeamRol, dto,
            rij => simulatie.ValideerAsync(competitieId, speler.Team, ronde, rij, ct));

        return NaarHttp(resultaat);
    }

    // POST /api/teambeslissingen/finance/indienen of /people/indienen
    [HttpPost("{onderdeel}/indienen")]
    public async Task<IActionResult> Indienen(string onderdeel, CancellationToken ct)
    {
        if (!TeamBeslissingenService.Onderdelen.Contains(onderdeel))
        {
            return NotFound(new { message = "Dit onderdeel bestaat niet." });
        }

        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        // Na het einde van de ronde telt een indiening niet meer
        if (!await simulatie.ActiefAsync(competitieId, ronde, ct))
        {
            return BadRequest(new { message = "Er is geen actieve ronde voor jouw team." });
        }

        return NaarHttp(await service.IndienenAsync(competitieId, speler.Team, ronde, speler.TeamRol, onderdeel));
    }

    // POST /api/teambeslissingen/finance/goedkeuren of /people/goedkeuren (alleen de Resort manager)
    [HttpPost("{onderdeel}/goedkeuren")]
    public Task<IActionResult> Goedkeuren(string onderdeel, CancellationToken ct) =>
        ManagerActieAsync(onderdeel, ct, (competitieId, team, ronde, rol) =>
            service.GoedkeurenAsync(competitieId, team, ronde, rol, onderdeel));

    // POST /api/teambeslissingen/finance/terugsturen of /people/terugsturen, met { "reden": "..." }
    [HttpPost("{onderdeel}/terugsturen")]
    public Task<IActionResult> Terugsturen(string onderdeel, [FromBody] TerugsturenDto dto, CancellationToken ct) =>
        ManagerActieAsync(onderdeel, ct, (competitieId, team, ronde, rol) =>
            service.TerugsturenAsync(competitieId, team, ronde, rol, onderdeel, dto.Reden));

    // PUT /api/teambeslissingen/notitie: de strategische notitie van de Resort manager
    [HttpPut("notitie")]
    public async Task<IActionResult> SlaNotitieOp([FromBody] NotitieDto dto, CancellationToken ct)
    {
        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        return NaarHttp(await service.SlaNotitieOpAsync(competitieId, speler.Team, ronde, speler.TeamRol, dto.Notitie));
    }

    // POST /api/teambeslissingen/budget/vrijgeven: de Resort manager verdeelt het budget en geeft het vrij.
    // Daarna ligt de verdeling vast voor de rest van de ronde.
    [HttpPost("budget/vrijgeven")]
    public async Task<IActionResult> GeefBudgetVrij([FromBody] VerdelingDto dto, CancellationToken ct)
    {
        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        var resultaat = await service.GeefBudgetVrijAsync(competitieId, speler.Team, ronde, speler.TeamRol, dto.BudgetVerdeling,
            rij => simulatie.ValideerAsync(competitieId, speler.Team, ronde, rij, ct));

        return NaarHttp(resultaat);
    }

    // Goedkeuren en terugsturen hebben dezelfde controles: bestaat het onderdeel,
    // zit de speler in een team met een rol, en loopt de ronde nog?
    private async Task<IActionResult> ManagerActieAsync(
        string onderdeel, CancellationToken ct,
        Func<int, string, int, string, Task<OnderdeelResultaat>> actie)
    {
        if (!TeamBeslissingenService.Onderdelen.Contains(onderdeel))
        {
            return NotFound(new { message = "Dit onderdeel bestaat niet." });
        }

        using var slot = await RondeSlot.NeemAsync(ct);
        var speler = await userManager.GetUserAsync(User);
        if (speler is null) return Unauthorized();
        if (GeenTeamOfRol(speler) is { } fout) return fout;

        var competitieId = await beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await beslissingenService.HuidigeRondeAsync(speler.Team);

        if (!await simulatie.ActiefAsync(competitieId, ronde, ct))
        {
            return BadRequest(new { message = "Er is geen actieve ronde voor jouw team." });
        }

        return NaarHttp(await actie(competitieId, speler.Team, ronde, speler.TeamRol));
    }

    private IActionResult? GeenTeamOfRol(User speler)
    {
        if (string.IsNullOrEmpty(speler.Team) || string.IsNullOrEmpty(speler.TeamRol))
        {
            return BadRequest(new { message = "Kies eerst een team en een rol op het startscherm." });
        }
        return null;
    }

    // Van de uitkomst van de service naar een HTTP-antwoord
    private IActionResult NaarHttp(OnderdeelResultaat resultaat)
    {
        var body = new { message = resultaat.Melding };

        return resultaat.Uitkomst switch
        {
            OnderdeelUitkomst.Gelukt => Ok(body),
            OnderdeelUitkomst.Verboden => StatusCode(StatusCodes.Status403Forbidden, body),
            OnderdeelUitkomst.AlIngediend or OnderdeelUitkomst.WachtOpBudget => Conflict(body),
            _ => BadRequest(body)
        };
    }
}
