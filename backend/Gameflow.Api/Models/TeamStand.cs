namespace Gameflow.Api.Models;

public class TeamStand
{
    public int Id { get; set; }

    // NIEUW: resultaten horen bij één competitie.
    public int CompetitieId { get; set; }

    public required string ResortType { get; set; }   // "beach", "winter", "cruise" of "city"

    public int RondeNummer { get; set; }

    public decimal Budget { get; set; }

    public int AantalKamers { get; set; }

    public int AantalMedewerkers { get; set; }

    public int Bezettingsgraad { get; set; }          // in procenten

    public decimal Kamerprijs { get; set; }

    public decimal Winst { get; set; }

    // Null voor oudere rondes en Custom. Een ronde telt dertig nachten.
    public int? GevraagdeNachten { get; set; }
    public int? GeboekteNachten { get; set; }

    public decimal Omzet { get; set; }
    public decimal Kosten { get; set; }
    public decimal Rondescore { get; set; }

    public int Gasttevredenheid { get; set; }         // 0 - 100

    public int Personeelstevredenheid { get; set; }   // 0 - 100

    public int Duurzaamheidsscore { get; set; }       // 0 - 100

    public decimal Marktaandeel { get; set; }             // in procenten
}