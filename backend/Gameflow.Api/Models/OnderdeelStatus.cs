namespace Gameflow.Api.Models;

// De status van één onderdeel (Finance of People) van de beslissingen in een ronde.
//  - Concept: opgeslagen, nog niet ingediend (mag nog worden gewijzigd)
//  - Ingediend: klaar; ligt vast tot de Resort manager het terugstuurt
//  - Goedgekeurd: de Resort manager heeft het goedgekeurd; ligt vast
//  - Teruggestuurd: de Resort manager heeft het teruggestuurd (met reden); weer te wijzigen
public static class OnderdeelStatus
{
    public const string Concept = "Concept";
    public const string Ingediend = "Ingediend";
    public const string Goedgekeurd = "Goedgekeurd";
    public const string Teruggestuurd = "Teruggestuurd";

    // Telt dit onderdeel mee aan het einde van de ronde? (zie de tabel in het plan)
    // Goedgekeurd en Ingediend: de ingevulde keuzes. Concept en Teruggestuurd: de standaardkeuzes.
    // Goedkeuring is dus een controle, geen voorwaarde: een afwezige manager laat het werk niet wegvallen.
    public static bool TeltMee(string status) => status == Ingediend || status == Goedgekeurd;

    // Ligt het onderdeel vast, zodat de speler het niet meer kan wijzigen?
    public static bool LigtVast(string status) => status == Ingediend || status == Goedgekeurd;
}
