using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

// Hoe het opslaan of indienen van een onderdeel afliep. De controller maakt er een HTTP-status van.
public enum OnderdeelUitkomst
{
    Gelukt,             // 200
    Verboden,           // 403: deze rol mag dit onderdeel niet invullen
    AlIngediend,        // 409: het onderdeel is al ingediend en ligt vast
    NogNietOpgeslagen,  // 400: indienen kan pas na opslaan
    Ongeldig            // 400: een keuze is ongeldig of het budget is te laag
}

public record OnderdeelResultaat(OnderdeelUitkomst Uitkomst, string Melding);

// Beslissingen per onderdeel, met een rolcontrole (stap 2 van de teamrollen).
// Er blijft één Beslissingen-rij per team per ronde per competitie; de berekening verandert niet.
// Elke rol werkt alleen de velden van zijn eigen onderdeel bij, zodat teamleden
// elkaars werk niet overschrijven.
public class TeamBeslissingenService(GameflowDb db)
{
    // De twee onderdelen heten hetzelfde als de rol die ze invult
    public const string Finance = TeamRollen.Finance;
    public const string People = TeamRollen.People;
    public static readonly string[] Onderdelen = [Finance, People];

    // Mag iemand met deze rol dit onderdeel invullen?
    // - Finance vult Finance in, People vult People in.
    // - De Resort manager mag een onderdeel overnemen als niemand in het team die rol heeft.
    public static bool MagBewerken(string teamRol, string onderdeel, IEnumerable<string> rollenInTeam)
    {
        if (teamRol == onderdeel)
        {
            return true;
        }

        return teamRol == TeamRollen.ResortManager && !rollenInTeam.Contains(onderdeel);
    }

    // Welke rollen zijn in dit team al gekozen?
    public Task<List<string>> RollenInTeamAsync(string team) =>
        db.Users.Where(u => u.Team == team && u.TeamRol != "").Select(u => u.TeamRol).ToListAsync();

    // Finance & Operations slaat zijn onderdeel op als concept.
    // valideer: de controle van de hele rij (in de app SimulatieService.ValideerAsync,
    // die ook de kosten invult). Zo test je de rolcontrole zonder actieve ronde.
    public async Task<OnderdeelResultaat> SlaFinanceOpAsync(
        int competitieId, string team, int ronde, string teamRol,
        FinanceInputDto dto, Func<Beslissingen, Task<string?>> valideer)
    {
        var (fout, rij) = await RijVoorOpslaanAsync(competitieId, team, ronde, teamRol, Finance);
        if (fout is not null) return fout;

        // Alleen de velden van Finance
        rij!.Kamerprijs = dto.Kamerprijs;
        rij.Korting = dto.Korting;
        rij.TypeInvestering = dto.TypeInvestering;
        rij.DuurzaamheidMaatregel = dto.DuurzaamheidMaatregel;
        rij.OnderhoudsNiveau = dto.OnderhoudsNiveau;

        return await ValideerEnBewaarAsync(rij, valideer, "Finance & Operations is opgeslagen als concept.");
    }

    // People & Experience slaat zijn onderdeel op als concept
    public async Task<OnderdeelResultaat> SlaPeopleOpAsync(
        int competitieId, string team, int ronde, string teamRol,
        PeopleInputDto dto, Func<Beslissingen, Task<string?>> valideer)
    {
        var (fout, rij) = await RijVoorOpslaanAsync(competitieId, team, ronde, teamRol, People);
        if (fout is not null) return fout;

        // Alleen de velden van People ("Geen" slaan we op als leeg, net als bij de extra beslissingen)
        rij!.AantalMedewerkers = dto.AantalMedewerkers;
        rij.PersoneelTraining = LeegAlsGeen(dto.PersoneelTraining);
        rij.MarketingBudget = dto.MarketingBudget;
        rij.MarketingFocus = dto.MarketingFocus;
        rij.MarketingKanaal = LeegAlsGeen(dto.MarketingKanaal);
        rij.DoelGroep = LeegAlsGeen(dto.DoelGroep);

        return await ValideerEnBewaarAsync(rij, valideer, "People & Experience is opgeslagen als concept.");
    }

    // Een onderdeel indienen: daarna ligt het vast (tot de manager het terugstuurt, stap 4)
    public async Task<OnderdeelResultaat> IndienenAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel)
    {
        if (!MagBewerken(teamRol, onderdeel, await RollenInTeamAsync(team)))
        {
            return GeenToegang(onderdeel);
        }

        var rij = await VindRijAsync(competitieId, team, ronde);
        if (rij is null)
        {
            return new(OnderdeelUitkomst.NogNietOpgeslagen, "Sla je keuzes eerst op voordat je ze indient.");
        }

        if (StatusVan(rij, onderdeel) == OnderdeelStatus.Ingediend)
        {
            return new(OnderdeelUitkomst.AlIngediend, "Dit onderdeel is al ingediend.");
        }

        if (onderdeel == Finance) rij.FinanceStatus = OnderdeelStatus.Ingediend;
        else rij.PeopleStatus = OnderdeelStatus.Ingediend;

        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, "Je onderdeel is ingediend.");
    }

    // Alles wat een speler van de beslissingen van zijn team in deze ronde mag zien
    public async Task<TeamBeslissingenResponse> GetVoorTeamAsync(int competitieId, string team, int ronde, string teamRol)
    {
        var teamleden = await db.Users
            .Where(u => u.Team == team)
            .OrderBy(u => u.DisplayName)
            .Select(u => new TeamlidResponse(u.DisplayName, u.TeamRol))
            .ToListAsync();

        var rollen = teamleden.Where(t => t.TeamRol != "").Select(t => t.TeamRol).ToList();
        var magBewerken = Onderdelen.Where(o => MagBewerken(teamRol, o, rollen)).ToList();

        var b = await db.beslissingen.AsNoTracking().FirstOrDefaultAsync(r =>
            r.CompetitieId == competitieId && r.ResortType == team && r.RondeNummer == ronde);

        var beslissing = b is null ? null : new BeslissingResponse(
            b.Kamerprijs, b.MarketingBudget, b.MarketingFocus, b.AantalMedewerkers,
            b.TypeInvestering, b.InvesteringKosten, b.DuurzaamheidMaatregel,
            b.DuurzaamheidKosten, b.OnderhoudsNiveau,
            b.DoelGroep, b.MarketingKanaal, b.PersoneelTraining, b.Korting);

        return new TeamBeslissingenResponse(
            competitieId, ronde, teamRol, magBewerken,
            b?.FinanceStatus ?? OnderdeelStatus.Concept,
            b?.PeopleStatus ?? OnderdeelStatus.Concept,
            beslissing, teamleden);
    }

    // ---- hulpmethoden ----

    // Rolcontrole + status-controle, en dan de bestaande rij of een nieuwe rij met standaardkeuzes
    private async Task<(OnderdeelResultaat? fout, Beslissingen? rij)> RijVoorOpslaanAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel)
    {
        if (!MagBewerken(teamRol, onderdeel, await RollenInTeamAsync(team)))
        {
            return (GeenToegang(onderdeel), null);
        }

        var rij = await VindRijAsync(competitieId, team, ronde);

        if (rij is not null && StatusVan(rij, onderdeel) == OnderdeelStatus.Ingediend)
        {
            return (new(OnderdeelUitkomst.AlIngediend,
                "Dit onderdeel is al ingediend en kan niet meer worden gewijzigd."), null);
        }

        return (null, rij ?? await NieuweRijAsync(competitieId, team, ronde));
    }

    // Eerst de hele rij laten controleren; alleen als die klopt, opslaan
    private async Task<OnderdeelResultaat> ValideerEnBewaarAsync(
        Beslissingen rij, Func<Beslissingen, Task<string?>> valideer, string melding)
    {
        var fout = await valideer(rij);
        if (fout is not null)
        {
            // Niet opslaan: SaveChanges wordt niet aangeroepen
            return new(OnderdeelUitkomst.Ongeldig, fout);
        }

        if (rij.Id == 0)
        {
            db.beslissingen.Add(rij);
        }

        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, melding);
    }

    private Task<Beslissingen?> VindRijAsync(int competitieId, string team, int ronde) =>
        db.beslissingen.FirstOrDefaultAsync(b =>
            b.CompetitieId == competitieId && b.ResortType == team && b.RondeNummer == ronde);

    // De eerste speler die iets opslaat maakt de rij aan. Het andere onderdeel krijgt
    // de standaardkeuzes (zelfde als wanneer een team niets indient), zodat de rij
    // altijd een geldige invoer voor de berekening is.
    private async Task<Beslissingen> NieuweRijAsync(int competitieId, string team, int ronde)
    {
        var vorige = await db.TeamStanden
            .Where(t => t.CompetitieId == competitieId && t.ResortType == team && t.RondeNummer < ronde)
            .OrderByDescending(t => t.RondeNummer)
            .FirstOrDefaultAsync();

        if (vorige is null)
        {
            // Nog geen stand: begin bij het startprofiel van het team
            var teamRij = await db.Teams.AsNoTracking().Include(t => t.Startprofiel)
                .FirstOrDefaultAsync(t => t.CompetitieId == competitieId && t.ResortType == team);

            if (teamRij?.Startwaarden is { } profiel)
            {
                vorige = SimulatieBerekening.Start(profiel, competitieId);
            }
        }

        var rij = vorige is not null
            ? SimulatieBerekening.Standaard(vorige, ronde)
            : new Beslissingen
            {
                AantalMedewerkers = 1, MarketingFocus = "Alle doelgroepen",
                TypeInvestering = "Geen", DuurzaamheidMaatregel = "Geen", OnderhoudsNiveau = "Minimaal"
            };

        rij.CompetitieId = competitieId;
        rij.ResortType = team;
        rij.RondeNummer = ronde;
        return rij;
    }

    private static string StatusVan(Beslissingen rij, string onderdeel) =>
        onderdeel == Finance ? rij.FinanceStatus : rij.PeopleStatus;

    private static string? LeegAlsGeen(string? waarde) =>
        string.IsNullOrEmpty(waarde) || waarde == "Geen" ? null : waarde;

    private static OnderdeelResultaat GeenToegang(string onderdeel) => new(OnderdeelUitkomst.Verboden,
        onderdeel == Finance
            ? "Alleen Finance & Operations mag dit onderdeel invullen."
            : "Alleen People & Experience mag dit onderdeel invullen.");
}
