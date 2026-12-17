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

        // Get all open competitions (afgesloten competities staan niet meer in de lijst)
        [HttpGet]
        public async Task<IActionResult> GetCompetities(CancellationToken ct)
        {
            var competities = await _db.Competities
                .AsNoTracking()
                .Where(c => !c.IsAfgesloten)
                .OrderBy(c => c.Id)
                .ToListAsync(ct);

            return Ok(competities);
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
            // We hebben de rijen uit de database nodig, want het team verwijst naar het Id van zijn profiel.
            var profielen = await _db.ResortStartprofielen
                .AsNoTracking()
                .Where(p => p.Modus == modus)
                .ToListAsync(ct);

            if (verzoek.Teams.Any(t => !profielen.Any(p => p.ResortType == t.ResortType)))
            {
                return BadRequest("Niet alle teams hebben een startprofiel.");
            }

            // Create the competition with the selected mode.
            // Geen Id invullen: de database kiest het Id (identity-kolom).
            var competitie = new Competitie
            {
                Naam = verzoek.Naam,
                AantalTeams = verzoek.AantalTeams,
                Modus = modus,
                IsGestart = false
            };

            _db.Competities.Add(competitie);

            // Eerst opslaan: daarna heeft competitie.Id een waarde die we bij de teams en rondes nodig hebben
            await _db.SaveChangesAsync(ct);

            // Create teams with their selected starting profile
            foreach (var invoer in verzoek.Teams)
            {
                var profiel = profielen.First(p => p.ResortType == invoer.ResortType);

                _db.Teams.Add(new Team
                {
                    Naam = invoer.Naam,
                    ResortType = invoer.ResortType,
                    CompetitieId = competitie.Id,
                    StartprofielId = profiel.Id
                });
            }

            // Maak de rondes aan met hun gekozen duur.
            for (int i = 0; i < verzoek.Rondes.Count; i++)
            {
                _db.Rondes.Add(new Ronde
                {
                    Nummer = i + 1,
                    DuurMinuten = verzoek.Rondes[i].DuurMinuten,
                    GestartOpUtc = null,
                    CompetitieId = competitie.Id
                });
            }

            await _db.SaveChangesAsync(ct);

            return Ok(competitie);
        }

        // Get all rounds of a competition
        [HttpGet("{competitieId}/rondes")]
        public async Task<IActionResult> GetRondes(int competitieId, CancellationToken ct)
        {
            bool bestaat = await _db.Competities.AnyAsync(c => c.Id == competitieId, ct);

            if (!bestaat)
            {
                return NotFound(
                    "De competitie bestaat niet.");
            }

            var rondes = await _db.Rondes
                .AsNoTracking()
                .Where(r => r.CompetitieId == competitieId)
                .OrderBy(r => r.Nummer)
                .ToListAsync(ct);

            return Ok(rondes);
        }

        // Een lopende ronde direct stoppen. De volgende ronde start bewust niet vanzelf:
        // de spelers zien eerst hun feedback, daarna start de begeleider zelf de volgende ronde.
        [HttpPost("{competitieId}/rondes/{nummer}/stoppen")]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public async Task<IActionResult> StopRonde(int competitieId, int nummer, CancellationToken ct)
        {
            using var slot = await RondeSlot.NeemAsync(ct);

            var competitie = await _db.Competities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == competitieId, ct);
            if (competitie == null) return NotFound("De competitie bestaat niet.");
            if (competitie.IsAfgesloten) return BadRequest("Deze competitie is afgesloten.");

            var ronde = await _db.Rondes.FirstOrDefaultAsync(r => r.CompetitieId == competitieId && r.Nummer == nummer, ct);
            if (ronde == null) return NotFound("De ronde bestaat niet.");

            if (!Spelronde.Stop(ronde, DateTime.UtcNow))
            {
                return BadRequest("Deze ronde loopt niet.");
            }

            await _db.SaveChangesAsync(ct);

            // Meteen de resultaten en feedback van de ronde berekenen
            await _simulatie.VerwerkAfgelopenRondesAsync(competitieId, ct);

            return Ok(ronde);
        }

        // Start a round manually
        [HttpPost("{competitieId}/rondes/{nummer}/start")]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public async Task<IActionResult> StartRonde(
            int competitieId, int nummer, CancellationToken ct)
        {
            // NIEUW: vergrendel ook de databaseversie van de ronde.
            using var slot = await RondeSlot.NeemAsync(ct);
            // Find the competition (zonder AsNoTracking: we passen hem straks aan)
            var competitie = await _db.Competities
                .FirstOrDefaultAsync(c => c.Id == competitieId, ct);

            if (competitie == null)
            {
                return NotFound(
                    "De competitie bestaat niet.");
            }

            // Find the selected round
            var ronde = await _db.Rondes
                .FirstOrDefaultAsync(r =>
                    r.CompetitieId == competitieId &&
                    r.Nummer == nummer, ct);

            if (ronde == null)
            {
                return NotFound(
                    "De ronde bestaat niet.");
            }

            // Een afgesloten competitie kan niet verder
            if (competitie.IsAfgesloten)
            {
                return BadRequest(
                    "Deze competitie is afgesloten.");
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
                var vorigeRonde = await _db.Rondes
                    .FirstOrDefaultAsync(r =>
                        r.CompetitieId == competitieId &&
                        r.Nummer == nummer - 1, ct);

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

                // Wil de begeleider niet wachten, dan stopt hij eerst de ronde (StopRonde)
                if (DateTime.UtcNow < vorigeEindtijd)
                {
                    return BadRequest(
                        "De vorige ronde is nog bezig. Stop hem eerst.");
                }
            }

            // Check that all teams exist.
            // Elk team heeft altijd een startprofiel: de foreign key StartprofielId is verplicht.
            if (nummer == 1)
            {
                int aantalTeams = await _db.Teams
                    .CountAsync(t => t.CompetitieId == competitieId, ct);

                if (aantalTeams != competitie.AantalTeams)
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
            await _db.SaveChangesAsync(ct);

            return Ok(new
            {
                ronde.Nummer,
                ronde.DuurMinuten,
                ronde.GestartOpUtc
            });
        }

        // POST /api/competities/5/afsluiten: de spelbegeleider sluit een competitie af.
        // Er wordt niets verwijderd: beslissingen en standen blijven bewaard.
        [HttpPost("{competitieId}/afsluiten")]
        [Authorize(Roles = Roles.Spelbegeleider)]
        public async Task<IActionResult> SluitAf(int competitieId, CancellationToken ct)
        {
            using var slot = await RondeSlot.NeemAsync(ct);
            // Zonder AsNoTracking: we passen de competitie aan
            var competitie = await _db.Competities
                .FirstOrDefaultAsync(c => c.Id == competitieId, ct);

            if (competitie == null)
            {
                return NotFound(
                    "De competitie bestaat niet.");
            }

            if (competitie.IsAfgesloten)
            {
                return Conflict(
                    "Deze competitie is al afgesloten.");
            }

            // NIEUW: bewaar eerst alle afgeronde rondes voordat de competitie wordt afgesloten.
            await _simulatie.VerwerkAfgelopenRondesAsync(competitieId, ct);
            competitie.IsAfgesloten = true;
            await _db.SaveChangesAsync(ct);

            return NoContent();
        }

        // Get the status of a round
        [HttpGet("{competitieId}/rondes/{nummer}/status")]
        public async Task<IActionResult> GetRondeStatus(
            int competitieId, int nummer, CancellationToken ct)
        {
            // Find the selected round
            var ronde = await _db.Rondes
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.CompetitieId == competitieId &&
                    r.Nummer == nummer, ct);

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