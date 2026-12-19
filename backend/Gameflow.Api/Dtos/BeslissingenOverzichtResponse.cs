namespace Gameflow.Api.Dtos;

// Wat de begeleider ziet op de pagina "Beslissingen": per team wat er in een ronde is ingediend
public record BeslissingenOverzichtResponse(
    int CompetitieId,
    string? CompetitieNaam,
    int Ronde,
    int AantalRondes,
    List<TeamBeslissingResponse> Teams);

// Eén team. Beslissing is null als het team in deze ronde nog niets heeft ingediend.
public record TeamBeslissingResponse(
    string ResortType,
    bool Ingediend,
    BeslissingResponse? Beslissing);

// De beslissingen zelf (standaard + extra)
public record BeslissingResponse(
    decimal Kamerprijs,
    decimal MarketingBudget,
    string MarketingFocus,
    int AantalMedewerkers,
    string TypeInvestering,
    decimal InvesteringKosten,
    string DuurzaamheidMaatregel,
    decimal DuurzaamheidKosten,
    string OnderhoudsNiveau,
    string? DoelGroep,
    string? MarketingKanaal,
    string? PersoneelTraining,
    int? Korting,
    // Stap 5 teamrollen: extra beslissing per rol
    string BudgetVerdeling,
    string? Energiecontract,
    string? Gastenprogramma, int ExtraKamers = 0);