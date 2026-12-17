using Gameflow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gameflow.Api.Controllers;

// Beveiliging: het woordspel is alleen voor ingelogde gebruikers
[ApiController]
[Authorize]
[Route("api/woordspel")]
[Tags("Woordspel")]
public class WoordspelController : ControllerBase
{
    private readonly IWoordspelService _woordspelService;

    public WoordspelController(IWoordspelService woordspelService)
    {
        _woordspelService = woordspelService;
    }

    [HttpGet("start")]
    public IActionResult StartSpel()
    {
        return Ok(_woordspelService.StartSpel());
    }

    [HttpPost("raad")]
    public IActionResult Raad([FromBody] RaadWoordRequest request)
    {
        var (ok, statusCode, foutmelding, status) = _woordspelService.Raad(request);
        if (!ok)
            return StatusCode(statusCode, foutmelding);

        return Ok(status);
    }
}