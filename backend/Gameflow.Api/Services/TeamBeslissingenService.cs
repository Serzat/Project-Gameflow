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
    Ongeldig,           // 400: een keuze is ongeldig of het budget is te laag
    WachtOpBudget       // 409: de Resort manager heeft het budget nog niet vrijgegeven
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

    // Mogen Finance en People al opslaan? Pas als de Resort manager het budget heeft vrijgegeven.
    // Zit er geen manager in het team, dan kan niemand vrijgeven: dan geldt meteen 50/50.
    public static bool BudgetIsVrij(Beslissingen? rij, IEnumerable<string> rollenInTeam) =>
        rij?.BudgetVrijgegeven == true || !rollenInTeam.Contains(TeamRollen.ResortManager);

    private static readonly OnderdeelResultaat WachtOpManager = new(OnderdeelUitkomst.WachtOpBudget,
        "Wacht tot de Resort manager het budget heeft vrijgegeven. Je kunt alvast kiezen, maar nog niet opslaan.");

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
        rij.Energiecontract = string.IsNullOrEmpty(dto.Energiecontract) || dto.Energiecontract == "Grijs" ? null : dto.Energiecontract;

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
        rij.Gastenprogramma = LeegAlsGeen(dto.Gastenprogramma);

        return await ValideerEnBewaarAsync(rij, valideer, "People & Experience is opgeslagen als concept.");
    }

    // Een onderdeel indienen: daarna ligt het vast (tot de manager het terugstuurt, stap 4)
    public async Task<OnderdeelResultaat> IndienenAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel)
    {
        var rollen = await RollenInTeamAsync(team);
        if (!MagBewerken(teamRol, onderdeel, rollen))
        {
            return GeenToegang(onderdeel);
        }

        var rij = await VindRijAsync(competitieId, team, ronde);
        if (!BudgetIsVrij(rij, rollen))
        {
            return WachtOpManager;
        }

        if (rij is null)
        {
            return new(OnderdeelUitkomst.NogNietOpgeslagen, "Sla je keuzes eerst op voordat je ze indient.");
        }

        if (OnderdeelStatus.LigtVast(StatusVan(rij, onderdeel)))
        {
            return new(OnderdeelUitkomst.AlIngediend, "Dit onderdeel is al ingediend.");
        }

        // Opnieuw ingediend na terugsturen: de oude reden is dan afgehandeld
        ZetStatus(rij, onderdeel, OnderdeelStatus.Ingediend, reden: null);

        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, "Je onderdeel is ingediend.");
    }

    // ---- Resort manager (stap 4) ----

    // Goedkeuren: een controle, geen voorwaarde. Ook zonder goedkeuring telt een ingediend onderdeel.
    public async Task<OnderdeelResultaat> GoedkeurenAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel)
    {
        if (teamRol != TeamRollen.ResortManager)
        {
            return AlleenManager();
        }

        var rij = await VindRijAsync(competitieId, team, ronde);
        if (rij is null || StatusVan(rij, onderdeel) != OnderdeelStatus.Ingediend)
        {
            return new(OnderdeelUitkomst.Ongeldig, "Je kunt alleen een ingediend onderdeel goedkeuren.");
        }

        ZetStatus(rij, onderdeel, OnderdeelStatus.Goedgekeurd, reden: null);
        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, "Het onderdeel is goedgekeurd.");
    }

    // Terugsturen (veto): het onderdeel is weer te wijzigen. Wordt het niet opnieuw
    // ingediend vóór het einde van de ronde, dan gelden de standaardkeuzes.
    public async Task<OnderdeelResultaat> TerugsturenAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel, string reden)
    {
        if (teamRol != TeamRollen.ResortManager)
        {
            return AlleenManager();
        }

        if (string.IsNullOrWhiteSpace(reden))
        {
            return new(OnderdeelUitkomst.Ongeldig, "Geef een reden op.");
        }

        var rij = await VindRijAsync(competitieId, team, ronde);
        if (rij is null || !OnderdeelStatus.LigtVast(StatusVan(rij, onderdeel)))
        {
            return new(OnderdeelUitkomst.Ongeldig, "Je kunt alleen een ingediend of goedgekeurd onderdeel terugsturen.");
        }

        ZetStatus(rij, onderdeel, OnderdeelStatus.Teruggestuurd, reden.Trim());
        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, "Het onderdeel is teruggestuurd.");
    }

    // De strategische notitie van de manager voor deze ronde (leeg = weghalen)
    public async Task<OnderdeelResultaat> SlaNotitieOpAsync(
        int competitieId, string team, int ronde, string teamRol, string? notitie)
    {
        if (teamRol != TeamRollen.ResortManager)
        {
            return AlleenManager();
        }

        var rij = await VindRijAsync(competitieId, team, ronde);
        if (rij is null)
        {
            // Nog niemand heeft iets opgeslagen: maak de rij aan met de standaardkeuzes
            rij = await NieuweRijAsync(competitieId, team, ronde);
            db.beslissingen.Add(rij);
        }

        rij.ManagerNotitie = string.IsNullOrWhiteSpace(notitie) ? null : notitie.Trim();
        await db.SaveChangesAsync();
        return new(OnderdeelUitkomst.Gelukt, "Je notitie is opgeslagen.");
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
            b.DoelGroep, b.MarketingKanaal, b.PersoneelTraining, b.Korting,
            b.BudgetVerdeling, b.Energiecontract, b.Gastenprogramma);

        // Stap 5: het vrije budget en de verdeling (zelfde berekening als in SimulatieService.ValideerAsync)
        var vorige = await VorigeStandAsync(competitieId, team, ronde);
        decimal budget = Math.Max(0, vorige?.Budget ?? 0);
        string verdeling = b?.BudgetVerdeling ?? "50/50";
        decimal financeDeel = Math.Round(budget * SimulatieBerekening.Verdelingen.GetValueOrDefault(verdeling, 0.5m),
            0, MidpointRounding.AwayFromZero);

        decimal financeUit = 0, peopleUit = 0;
        if (b is not null)
        {
            var historie = SimulatieBerekening.HistorieSamenstellen(
                await db.beslissingen.AsNoTracking()
                    .Where(h => h.CompetitieId == competitieId && h.ResortType == team && h.RondeNummer < ronde)
                    .ToListAsync(),
                vorige ?? new TeamStand { CompetitieId = competitieId, ResortType = team });
            financeUit = SimulatieBerekening.FinanceUitgaven(b, historie);
            peopleUit = SimulatieBerekening.PeopleUitgaven(b, vorige?.AantalMedewerkers ?? b.AantalMedewerkers);
        }

        return new TeamBeslissingenResponse(
            competitieId, ronde, teamRol, magBewerken,
            b?.FinanceStatus ?? OnderdeelStatus.Concept,
            b?.PeopleStatus ?? OnderdeelStatus.Concept,
            b?.FinanceReden, b?.PeopleReden, b?.ManagerNotitie,
            beslissing, teamleden,
            budget, verdeling, financeDeel, budget - financeDeel, financeUit, peopleUit,
            BudgetIsVrij(b, rollen));
    }

    // Resort manager: aan het begin van de ronde het budget verdelen en vrijgeven.
    // Daarna mogen Finance en People opslaan, en ligt de verdeling vast voor deze ronde:
    // zo kan niemand al geld uitgeven voordat de verdeling bekend is, en verandert hij niet halverwege.
    public async Task<OnderdeelResultaat> GeefBudgetVrijAsync(
        int competitieId, string team, int ronde, string teamRol, string verdeling,
        Func<Beslissingen, Task<string?>> valideer)
    {
        if (teamRol != TeamRollen.ResortManager)
        {
            return AlleenManager();
        }

        var rij = await VindRijAsync(competitieId, team, ronde) ?? await NieuweRijAsync(competitieId, team, ronde);
        if (rij.BudgetVrijgegeven)
        {
            return new(OnderdeelUitkomst.AlIngediend,
                "Het budget is al vrijgegeven. De verdeling ligt vast voor deze ronde.");
        }

        rij.BudgetVerdeling = verdeling;
        rij.BudgetVrijgegeven = true;

        return await ValideerEnBewaarAsync(rij, valideer, $"Het budget is vrijgegeven: {verdeling} (Finance/People).");
    }

    // ---- hulpmethoden ----

    // Rolcontrole + status-controle, en dan de bestaande rij of een nieuwe rij met standaardkeuzes
    private async Task<(OnderdeelResultaat? fout, Beslissingen? rij)> RijVoorOpslaanAsync(
        int competitieId, string team, int ronde, string teamRol, string onderdeel)
    {
        var rollen = await RollenInTeamAsync(team);
        if (!MagBewerken(teamRol, onderdeel, rollen))
        {
            return (GeenToegang(onderdeel), null);
        }

        var rij = await VindRijAsync(competitieId, team, ronde);

        if (!BudgetIsVrij(rij, rollen))
        {
            return (WachtOpManager, null);
        }

        if (rij is not null && OnderdeelStatus.LigtVast(StatusVan(rij, onderdeel)))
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
        var vorige = await VorigeStandAsync(competitieId, team, ronde);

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

    // De stand waar deze ronde mee begint: de laatste berekende ronde, of anders het
    // startprofiel van het team. Null als er geen competitie of profiel is.
    private async Task<TeamStand?> VorigeStandAsync(int competitieId, string team, int ronde)
    {
        var vorige = await db.TeamStanden.AsNoTracking()
            .Where(t => t.CompetitieId == competitieId && t.ResortType == team && t.RondeNummer < ronde)
            .OrderByDescending(t => t.RondeNummer)
            .FirstOrDefaultAsync();

        if (vorige is not null)
        {
            return vorige;
        }

        var teamRij = await db.Teams.AsNoTracking().Include(t => t.Startprofiel)
            .FirstOrDefaultAsync(t => t.CompetitieId == competitieId && t.ResortType == team);

        return teamRij?.Startwaarden is { } profiel ? SimulatieBerekening.Start(profiel, competitieId) : null;
    }

    private static string StatusVan(Beslissingen rij, string onderdeel) =>
        onderdeel == Finance ? rij.FinanceStatus : rij.PeopleStatus;

    // Status en reden horen bij elkaar: alleen Teruggestuurd heeft een reden
    private static void ZetStatus(Beslissingen rij, string onderdeel, string status, string? reden)
    {
        if (onderdeel == Finance)
        {
            rij.FinanceStatus = status;
            rij.FinanceReden = reden;
        }
        else
        {
            rij.PeopleStatus = status;
            rij.PeopleReden = reden;
        }
    }

    private static OnderdeelResultaat AlleenManager() =>
        new(OnderdeelUitkomst.Verboden, "Alleen de Resort manager mag dit doen.");

    private static string? LeegAlsGeen(string? waarde) =>
        string.IsNullOrEmpty(waarde) || waarde == "Geen" ? null : waarde;

    private static OnderdeelResultaat GeenToegang(string onderdeel) => new(OnderdeelUitkomst.Verboden,
        onderdeel == Finance
            ? "Alleen Finance & Operations mag dit onderdeel invullen."
            : "Alleen People & Experience mag dit onderdeel invullen.");
}
