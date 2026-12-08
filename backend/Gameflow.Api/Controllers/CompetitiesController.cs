using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Gameflow.Api.Accounts;
using Gameflow.Api.Models;
using Gameflow.Api.Data;
using Gameflow.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Controllers
{
    [ApiController]
    [Route("api/competities")]
    public class CompetitiesController : ControllerBase
    {
        private readonly IStartprofielService _startprofielService;
        private readonly GameflowDb _db;
        private readonly SimulatieService _simulatie;

        public CompetitiesController(IStartprofielService startprofielService, GameflowDb db, SimulatieService simulatie)
        {
            _startprofielService = startprofielService;
            _db = db;
            _simulatie = simulatie;
        }

        // Instellingen die de frontend gebruikt.
        [HttpGet("opties")]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public IActionResult GetOpties()
        {
            return Ok(new { Spelopties.AantalRondes, Spelopties.RondeDuren, Spelopties.ResortTypes });
        }

        // Get all competitions
        [HttpGet]
        public IActionResult GetCompetities()
        {
            return Ok(SpelGegevens.Competities);
        }

        // Create a competition with teams and rounds
        [HttpPost]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public async Task<IActionResult> MaakCompetitie(
            [FromBody] CompetitieAanmakenVerzoek verzoek, CancellationToken ct)
        {
            using var slot = await RondeSlot.NeemAsync(ct);
            // Check the request
            if (verzoek == null)
            {
                return BadRequest("Ongeldig verzoek.");
            }

            // Validate the competition name
            if (string.IsNullOrWhiteSpace(verzoek.Naam))
            {
                return BadRequest(
                    "De competitienaam is verplicht.");
            }

            // Allow between 2 and 4 teams
            if (verzoek.AantalTeams < 2 ||
                verzoek.AantalTeams > 4)
            {
                return BadRequest(
                    "Het aantal teams moet tussen 2 en 4 liggen.");
            }

            // Check the number of teams
            if (verzoek.Teams == null ||
                verzoek.Teams.Count != verzoek.AantalTeams)
            {
                return BadRequest(
                    "Het aantal ingevoerde teams klopt niet.");
            }

            // Gebruik hetzelfde aantal rondes als het overzicht.
            if (verzoek.Rondes == null ||
                verzoek.Rondes.Count != Spelopties.AantalRondes)
            {
                return BadRequest(
                    $"Er moeten {Spelopties.AantalRondes} rondes worden ingesteld.");
            }

            // The game host's chosen mode (standaard or custom) from the database
            string modus = await _startprofielService.GetGekozenModusAsync(ct);

            // Validate team names and selected profiles
            foreach (var team in verzoek.Teams)
            {
                if (string.IsNullOrWhiteSpace(team.Naam))
                {
                    return BadRequest(
                        "Alle teams moeten een naam hebben.");
                }

                if (!Spelopties.ResortTypes.Contains(team.ResortType))
                {
                    return BadRequest(
                        "Het resorttype moet beach, winter, cruise of city zijn.");
                }
            }

            // Elk resorttype kan maar één keer deelnemen.
            if (verzoek.Teams.Select(t => t.ResortType).Distinct().Count() != verzoek.AantalTeams)
            {
                return BadRequest("Elk team moet een uniek resorttype hebben.");
            }

            // Alleen de toegestane rondeduren accepteren.
            foreach (var ronde in verzoek.Rondes)
            {
                if (!Spelopties.RondeDuren.Contains(ronde.DuurMinuten))
                {
                    return BadRequest(
                        "De rondeduur moet 3, 5 of 15 minuten zijn.");
                }
            }

            // Controleer vooraf of alle gekozen startprofielen bestaan.
            var profielen = await _startprofielService.GetProfielenAsync(modus, ct);
            if (verzoek.Teams.Any(t => !profielen.Any(p => p.ResortType == t.ResortType)))
            {
                return BadRequest("Niet alle teams hebben een startprofiel.");
            }

            // Generate a new competition ID
            int competitieId = new[] {
                SpelGegevens.Competities.Select(c => c.Id).DefaultIfEmpty(0).Max(),
                await _db.beslissingen.Select(b => (int?)b.CompetitieId).MaxAsync(ct) ?? 0,
                await _db.TeamStanden.Select(t => (int?)t.CompetitieId).MaxAsync(ct) ?? 0,
                await _db.RondeTrekkingen.Select(t => (int?)t.CompetitieId).MaxAsync(ct) ?? 0,
                await _db.BehaaldeDoelen.Select(t => (int?)t.CompetitieId).MaxAsync(ct) ?? 0
            }.Max() + 1;

            // Create the competition with the selected mode
            var competitie = new Competitie
            {
                Id = competitieId,
                Naam = verzoek.Naam,
                AantalTeams = verzoek.AantalTeams,
                Modus = modus,
                IsGestart = false
            };

            SpelGegevens.Competities.Add(competitie);

            // Create teams with their selected starting values
            foreach (var invoer in verzoek.Teams)
            {
                // Generate a new team ID
                int teamId = SpelGegevens.Teams.Count == 0
                    ? 1
                    : SpelGegevens.Teams.Max(t => t.Id) + 1;

                // Get the starting values for this resort type from the database
                var startwaarden = profielen.First(p => p.ResortType == invoer.ResortType);

                // Create the team
                var team = new Team
                {
                    Id = teamId,
                    Naam = invoer.Naam,
                    ResortType = invoer.ResortType,
                    CompetitieId = competitieId,
                    Startwaarden = startwaarden
                };

                SpelGegevens.Teams.Add(team);
            }

            // Maak de rondes aan met hun gekozen duur.
            for (int i = 0; i < verzoek.Rondes.Count; i++)
            {
                // Generate a new round ID
                int rondeId = SpelGegevens.Rondes.Count == 0
                    ? 1
                    : SpelGegevens.Rondes.Max(r => r.Id) + 1;

                // Create the round
                var ronde = new Ronde
                {
                    Id = rondeId,
                    Nummer = i + 1,
                    DuurMinuten = verzoek.Rondes[i].DuurMinuten,
                    GestartOpUtc = null,
                    CompetitieId = competitieId
                };

                SpelGegevens.Rondes.Add(ronde);
            }

            return Ok(competitie);
        }

        // Get all rounds of a competition
        [HttpGet("{competitieId}/rondes")]
        public IActionResult GetRondes(int competitieId)
        {
            var competitie = SpelGegevens.Competities
                .FirstOrDefault(c => c.Id == competitieId);

            if (competitie == null)
            {
                return NotFound(
                    "De competitie bestaat niet.");
            }

            var rondes = SpelGegevens.Rondes
                .Where(r => r.CompetitieId == competitieId)
                .ToList();

            return Ok(rondes);
        }

        // Start a round manually
        [HttpPost("{competitieId}/rondes/{nummer}/start")]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public async Task<IActionResult> StartRonde(
            int competitieId, int nummer, CancellationToken ct)
        {
            using var slot = await RondeSlot.NeemAsync(ct);
            // Find the competition
            var competitie = SpelGegevens.Competities
                .FirstOrDefault(c => c.Id == competitieId);

            if (competitie == null)
            {
                return NotFound(
                    "De competitie bestaat niet.");
            }

            // Find the selected round
            var ronde = SpelGegevens.Rondes
                .FirstOrDefault(r =>
                    r.CompetitieId == competitieId &&
                    r.Nummer == nummer);

            if (ronde == null)
            {
                return NotFound(
                    "De ronde bestaat niet.");
            }

            // Prevent starting the same round twice
            if (ronde.GestartOpUtc != null)
            {
                return BadRequest(
                    "Deze ronde is al gestart.");
            }

            // Check if the previous round has finished
            if (nummer > 1)
            {
                var vorigeRonde = SpelGegevens.Rondes
                    .FirstOrDefault(r =>
                        r.CompetitieId == competitieId &&
                        r.Nummer == nummer - 1);

                if (vorigeRonde == null ||
                    vorigeRonde.GestartOpUtc == null)
                {
                    return BadRequest(
                        "Start eerst de vorige ronde.");
                }

                // Calculate the previous round's end time
                DateTime vorigeEindtijd =
                    vorigeRonde.GestartOpUtc.Value
                        .AddMinutes(vorigeRonde.DuurMinuten);

                if (DateTime.UtcNow < vorigeEindtijd)
                {
                    return BadRequest(
                        "De vorige ronde is nog bezig.");
                }
            }

            // Check that teams have starting values
            if (nummer == 1)
            {
                var teams = SpelGegevens.Teams
                    .Where(t => t.CompetitieId == competitieId)
                    .ToList();

                if (teams.Count != competitie.AantalTeams ||
                    teams.Any(t => t.Startwaarden == null))
                {
                    return BadRequest(
                        "Niet alle teams hebben startwaarden.");
                }
            }

            // NIEUW: verwerk vorige resultaten voordat de nieuwe ronde start.
            await _simulatie.VerwerkAfgelopenRondesAsync(competitieId, ct);

            // Save the start time in UTC
            ronde.GestartOpUtc = DateTime.UtcNow;
            competitie.IsGestart = true;

            return Ok(new
            {
                ronde.Nummer,
                ronde.DuurMinuten,
                ronde.GestartOpUtc
            });
        }

        // Get the status of a round
        [HttpGet("{competitieId}/rondes/{nummer}/status")]
        public async Task<IActionResult> GetRondeStatus(
            int competitieId, int nummer, CancellationToken ct)
        {
            // Find the selected round
            var ronde = SpelGegevens.Rondes
                .FirstOrDefault(r =>
                    r.CompetitieId == competitieId &&
                    r.Nummer == nummer);

            if (ronde == null)
            {
                return NotFound(
                    "De ronde bestaat niet.");
            }

            // Check if the round has started
            if (ronde.GestartOpUtc == null)
            {
                return Ok(new
                {
                    ronde.Nummer,
                    Status = "Nog niet gestart"
                });
            }

            // Calculate the round's end time
            DateTime eindtijd = ronde.GestartOpUtc.Value
                .AddMinutes(ronde.DuurMinuten);

            string status = "Actief";

            // Automatically consider the round finished
            if (DateTime.UtcNow >= eindtijd)
            {
                using var slot = await RondeSlot.NeemAsync(ct);
                await _simulatie.VerwerkAfgelopenRondesAsync(competitieId, ct);
                status = "Afgelopen";
            }

            return Ok(new
            {
                ronde.Nummer,
                ronde.DuurMinuten,
                Status = status,
                EindtijdUtc = eindtijd
            });
        }
    }
}