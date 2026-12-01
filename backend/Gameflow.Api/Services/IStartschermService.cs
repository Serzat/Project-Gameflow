using Gameflow.Api.Dtos;

namespace Gameflow.Api.Services;

public interface IStartschermService
{
    // De competitie en de teams met het aantal spelers
    Task<StartschermResponse> GetStartschermAsync(string? mijnTeam, CancellationToken ct);

    // Zet de speler in een team, als dat team nog plek heeft
    Task<DeelnameResultaat> NeemDeelAsync(string gebruikerId, string team, CancellationToken ct);
}

public enum DeelnameResultaat
{
    Gelukt,
    GebruikerNietGevonden,
    OnbekendTeam,
    AlInTeam,
    TeamVol
}
