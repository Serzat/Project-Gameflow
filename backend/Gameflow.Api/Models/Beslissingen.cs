using System.ComponentModel.DataAnnotations;

namespace Gameflow.Api.Models;

// De beslissingen van één team in één ronde van één competitie.
// Er is maximaal één rij per (CompetitieId, ResortType, RondeNummer).
public class Beslissingen {
    public int Id { get; set; }

    // De competitie waarin is beslist (0 = er liep nog geen competitie)
    public int CompetitieId { get; set; }

    // Het team = het resorttype: beach, winter, cruise of city
    public string ResortType { get; set; } = string.Empty;
    public int RondeNummer { get; set; }

    public decimal Kamerprijs { get; set; }
    public decimal MarketingBudget  { get; set; }
    public string MarketingFocus { get; set; } = string.Empty;
    public int AantalMedewerkers { get; set; }
    public string TypeInvestering { get; set; } = string.Empty;
    public decimal InvesteringKosten { get; set; }
    public string DuurzaamheidMaatregel { get; set; } = string.Empty;
    public decimal DuurzaamheidKosten { get; set; }
    public string OnderhoudsNiveau { get; set; } = string.Empty;

    // Extra beslissingen (mogen leeg blijven)
    public string? DoelGroep { get; set; }
    public string? MarketingKanaal { get; set; }
    public string? PersoneelTraining { get; set; }
    public int? Korting { get; set; }

    // Status per onderdeel (zie OnderdeelStatus). Elke rol werkt alleen zijn eigen onderdeel bij.
    // Finance: kamerprijs, korting, investering, duurzaamheid, onderhoud.
    // People: medewerkers, training, marketingbudget, focus, kanaal, doelgroep.
    public string FinanceStatus { get; set; } = OnderdeelStatus.Concept;
    public string PeopleStatus { get; set; } = OnderdeelStatus.Concept;

    // Waarom de Resort manager een onderdeel heeft teruggestuurd (leeg als dat niet zo is)
    [MaxLength(500)]
    public string? FinanceReden { get; set; }

    [MaxLength(500)]
    public string? PeopleReden { get; set; }

    // De strategische lijn van de Resort manager voor deze ronde
    [MaxLength(500)]
    public string? ManagerNotitie { get; set; }

    // ---- Extra beslissing per rol (stap 5) ----

    // Resort manager: verdeling van het vrije budget over Finance/People ("70/30", "50/50" of "30/70")
    [MaxLength(10)]
    public string BudgetVerdeling { get; set; } = "50/50";

    // Heeft de Resort manager het budget vrijgegeven? Pas dan mogen Finance en People
    // opslaan en indienen, en ligt de verdeling vast voor de rest van de ronde.
    public bool BudgetVrijgegeven { get; set; }

    // Finance & Operations: "Grijs" of "Groen" (leeg = Grijs)
    [MaxLength(20)]
    public string? Energiecontract { get; set; }

    // People & Experience: "Welkomstpakket" of "Activiteitenprogramma" (leeg = Geen)
    [MaxLength(30)]
    public string? Gastenprogramma { get; set; }
}