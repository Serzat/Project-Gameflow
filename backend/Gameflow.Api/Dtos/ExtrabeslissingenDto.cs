namespace Gameflow.Api.Dtos;

// Wat de frontend stuurt bij de extra beslissingen.
// Team en ronde bepaalt de backend zelf, net als bij de standaard beslissingen.
public class ExtrabeslissingenDto {
    public string? DoelGroep { get; set; }
    public string? MarketingKanaal { get; set; }
    public string? PersoneelTraining { get; set; }
    public int? Korting { get; set; }
}