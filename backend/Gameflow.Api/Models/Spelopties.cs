namespace Gameflow.Api.Models;

public static class Spelopties
{
    public static readonly string[] ResortTypes = ["beach", "winter", "cruise", "city"];

    public static readonly string[] Modi = ["standaard", "custom"];

    public static readonly string[] Kpis =
    [
        "budget", "aantalKamers", "aantalMedewerkers", "bezettingsgraad", "kamerprijs",
        "winst", "gasttevredenheid", "personeelstevredenheid", "duurzaamheidsscore", "marktaandeel"
    ];

    public const int AantalRondes = 8;

    // Een team bestaat uit maximaal (en voor de start minimaal) 3 spelers
    public const int MaxSpelersPerTeam = 3;
}