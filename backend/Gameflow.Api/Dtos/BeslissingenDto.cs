namespace Gameflow.Api.Dtos;

// Wat de frontend stuurt bij de standaard beslissingen.
// Team en ronde zitten er niet in: die bepaalt de backend zelf
// (team = de ingelogde speler, ronde = de huidige ronde van dat team).
public class BeslissingInputDto {
    public decimal Kamerprijs { get; set; }
    public decimal MarketingBudget { get; set; }
    public string MarketingFocus { get; set; } = string.Empty;
    public int AantalMedewerkers { get; set; }
    public string TypeInvestering { get; set; } = string.Empty;
    public decimal InvesteringKosten { get; set; }
    public string DuurzaamheidMaatregel { get; set; } = string.Empty;
    public decimal DuurzaamheidKosten { get; set; }
    public string OnderhoudsNiveau { get; set; } = string.Empty;
}