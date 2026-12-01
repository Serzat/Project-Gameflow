namespace Gameflow.Api.Dtos;

// Alles wat het startscherm nodig heeft (zelfde namen als in startscherm.jsx)
// MijnTeam: het resorttype van de ingelogde speler, of null als die nog geen team heeft
public record StartschermResponse(
    CompetitieInfo Competitie,
    int MaxSpelers,
    List<TeamPlek> Teams,
    string? MijnTeam);

// CompetitieNaam is null als de spelbegeleider nog geen competitie heeft aangemaakt
public record CompetitieInfo(string? Naam, int AantalTeams, string Status);

// Eén team op het startscherm. Id is het resorttype (beach, winter, cruise of city)
public record TeamPlek(string Id, string Naam, int Spelers, bool Vol);

// Wat de frontend stuurt als een speler een team kiest
public record DeelnemenVerzoek(string Team);
