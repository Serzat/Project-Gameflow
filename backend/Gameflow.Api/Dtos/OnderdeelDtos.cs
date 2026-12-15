using System.ComponentModel.DataAnnotations;

namespace Gameflow.Api.Dtos;

// Wat Finance & Operations opslaat. Alleen de velden van dit onderdeel,
// zodat Finance nooit de velden van People kan overschrijven.
public class FinanceInputDto
{
    public decimal Kamerprijs { get; set; }

    // Korting in procenten (0, 10, 15, 20 of 25); null = geen korting
    public int? Korting { get; set; }

    [Required]
    public string TypeInvestering { get; set; } = "";

    [Required]
    public string DuurzaamheidMaatregel { get; set; } = "";

    [Required]
    public string OnderhoudsNiveau { get; set; } = "";
}

// Wat People & Experience opslaat. Marketing hoort hier helemaal bij (budget, focus, kanaal, doelgroep).
public class PeopleInputDto
{
    [Range(1, 6)]
    public int AantalMedewerkers { get; set; }

    // "Geen" of null = geen training
    public string? PersoneelTraining { get; set; }

    public decimal MarketingBudget { get; set; }

    [Required]
    public string MarketingFocus { get; set; } = "";

    // "Geen" of null = geen kanaal / doelgroep
    public string? MarketingKanaal { get; set; }
    public string? DoelGroep { get; set; }
}

// De Resort manager stuurt een onderdeel terug, met een reden
public class TerugsturenDto
{
    [Required(ErrorMessage = "Geef een reden op.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "De reden moet 3 tot 500 tekens lang zijn.")]
    public string Reden { get; set; } = "";
}

// De strategische notitie van de Resort manager (leeg mag)
public class NotitieDto
{
    [StringLength(500, ErrorMessage = "De notitie mag maximaal 500 tekens lang zijn.")]
    public string? Notitie { get; set; }
}

// Een lid van het team met zijn rol (voor de tabs op de beslissingenpagina's)
public record TeamlidResponse(string Naam, string TeamRol);

// Wat een speler ziet van de beslissingen van zijn eigen team in de huidige ronde.
// Beslissing is null als nog niemand iets heeft opgeslagen.
public record TeamBeslissingenResponse(
    int CompetitieId,
    int Ronde,
    string MijnRol,
    IList<string> MagBewerken,
    string FinanceStatus,
    string PeopleStatus,
    string? FinanceReden,
    string? PeopleReden,
    string? ManagerNotitie,
    BeslissingResponse? Beslissing,
    IList<TeamlidResponse> Teamleden);
