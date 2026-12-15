namespace Gameflow.Api.Models;

// De status van één onderdeel (Finance of People) van de beslissingen in een ronde.
//  - Concept: opgeslagen, nog niet ingediend (mag nog worden gewijzigd)
//  - Ingediend: klaar; daarna niet meer te wijzigen
//  - Teruggestuurd: de Resort manager heeft het teruggestuurd (stap 4), weer te wijzigen
public static class OnderdeelStatus
{
    public const string Concept = "Concept";
    public const string Ingediend = "Ingediend";
    public const string Teruggestuurd = "Teruggestuurd";
}
