using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Gameflow.Api.Accounts;
using Gameflow.Api.Services;
using Gameflow.Api.Dtos;
namespace Gameflow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Speler)]
public class ExtrabeslissingenController : ControllerBase {

    private readonly ExtrabeslissingenService _service;
    private readonly BeslissingenService _beslissingenService;
    private readonly UserManager<User> _userManager;

    public ExtrabeslissingenController(
        ExtrabeslissingenService service,
        BeslissingenService beslissingenService,
        UserManager<User> userManager) {
        _service = service;
        _beslissingenService = beslissingenService;
        _userManager = userManager;
    }

    // POST /api/Extrabeslissingen: extra beslissingen van het team van de ingelogde speler
    [HttpPost]
    public async Task<IActionResult> PostExtrabeslissingen([FromBody] ExtrabeslissingenDto dto) {
        var speler = await _userManager.GetUserAsync(User);
        if (speler is null) {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(speler.Team)) {
            return BadRequest(new { message = "Je zit nog niet in een team. Kies eerst een team op het startscherm." });
        }

        var competitieId = await _beslissingenService.HuidigeCompetitieIdAsync(speler.Team);
        var ronde = await _beslissingenService.HuidigeRondeAsync(speler.Team);
        var gelukt = await _service.PostData(competitieId, speler.Team, ronde, dto);

        if (!gelukt) {
            return BadRequest(new {message = "Sla eerst standaard beslissingen op voordat je extra beslissingen opslaat."});
        }

        return Ok(new {message = "Extra beslissingen zijn opgeslagen.", team = speler.Team, ronde, competitieId});
    }
}