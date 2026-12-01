using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

public class StartschermService(GameflowDb db) : IStartschermService
{
    public async Task<StartschermResponse> GetStartschermAsync(string? mijnTeam, CancellationToken ct)
    {
        // De nieuwste competitie. ToList() maakt een kopie van de gedeelde lijst
        var competitie = SpelGegevens.Competities.ToList().LastOrDefault();

        // Teamnamen uit de competitie (bijv. "Team Horizon"). Geen competitie? Dan de resortnamen
        var competitieTeams = competitie is null
            ? []
            : SpelGegevens.Teams.ToList().Where(t => t.CompetitieId == competitie.Id).ToList();

        var types = competitieTeams.Count > 0
            ? competitieTeams.Select(t => t.ResortType).Distinct().ToList()
            : Spelopties.ResortTypes.ToList();

        // Hoeveel spelers zitten er nu in elk team?
        var aantallen = await TelSpelersAsync(ct);

        var teams = types.Select(type =>
        {
            int spelers = aantallen.GetValueOrDefault(type);
            string naam = competitieTeams.FirstOrDefault(t => t.ResortType == type)?.Naam ?? ResortNaam(type);
            return new TeamPlek(type, naam, spelers, spelers >= Spelopties.MaxSpelersPerTeam);
        }).ToList();

        string status = competitie is null ? "Nog geen competitie"
            : competitie.IsGestart ? "Gestart"
            : teams.All(t => t.Vol) ? "Teams compleet"
            : "Wachten op spelers";

        var info = new CompetitieInfo(competitie?.Naam, teams.Count, status);

        return new StartschermResponse(
            info,
            Spelopties.MaxSpelersPerTeam,
            teams,
            string.IsNullOrEmpty(mijnTeam) ? null : mijnTeam);
    }

    public async Task<DeelnameResultaat> NeemDeelAsync(string gebruikerId, string team, CancellationToken ct)
    {
        team = (team ?? "").Trim().ToLowerInvariant();

        if (!Spelopties.ResortTypes.Contains(team))
        {
            return DeelnameResultaat.OnbekendTeam;
        }

        var gebruiker = await db.Users.FirstOrDefaultAsync(u => u.Id == gebruikerId, ct);
        if (gebruiker is null)
        {
            return DeelnameResultaat.GebruikerNietGevonden;
        }

        // Je kunt maar bij één team horen
        if (!string.IsNullOrEmpty(gebruiker.Team))
        {
            return DeelnameResultaat.AlInTeam;
        }

        int spelers = await db.Users.CountAsync(u => u.Team == team, ct);
        if (spelers >= Spelopties.MaxSpelersPerTeam)
        {
            return DeelnameResultaat.TeamVol;
        }

        gebruiker.Team = team;
        await db.SaveChangesAsync(ct);

        return DeelnameResultaat.Gelukt;
    }

    // Resorttype -> aantal spelers in dat team
    private async Task<Dictionary<string, int>> TelSpelersAsync(CancellationToken ct)
    {
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Team != "")
            .GroupBy(u => u.Team)
            .Select(g => new { Team = g.Key, Aantal = g.Count() })
            .ToDictionaryAsync(x => x.Team, x => x.Aantal, ct);
    }

    // "beach" wordt "Beach Resort"
    private static string ResortNaam(string type) =>
        char.ToUpper(type[0]) + type[1..] + " Resort";
}
