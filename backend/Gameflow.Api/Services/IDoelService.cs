using Gameflow.Api.Dtos;

namespace Gameflow.Api.Services;

public interface IDoelService
{
    // Controleert welke doelen het team nu haalt, slaat nieuw behaalde doelen op
    // en geeft het level en de doelen van het huidige level terug.
    // huidigeWaarden: kpi-naam (bijv. "winst") -> huidige waarde
    // competitieId 0 = er loopt geen competitie
    Task<DoelenResponse> GetDoelenAsync(
        int competitieId,
        string resortType,
        int huidigeRonde,
        IReadOnlyDictionary<string, decimal> huidigeWaarden,
        CancellationToken ct, int competitieId = 0, bool verwerken = false);
}