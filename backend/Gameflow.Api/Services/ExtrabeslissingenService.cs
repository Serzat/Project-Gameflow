using Microsoft.EntityFrameworkCore;
using Gameflow.Api.Dtos;
using Gameflow.Api.Data;
namespace Gameflow.Api.Services;

public class ExtrabeslissingenService {
    private readonly GameflowDb _context;

    public ExtrabeslissingenService(GameflowDb context) {
        _context = context;
    }

    // Voegt de extra beslissingen toe aan de rij van de standaard beslissingen.
    // Geeft false terug als er voor dit team en deze ronde nog geen standaard beslissingen zijn.
    public async Task<bool> PostData(int competitieId, string resortType, int ronde, ExtrabeslissingenDto dto) {
        var record = await _context.beslissingen.FirstOrDefaultAsync(e => e.CompetitieId == competitieId
        && e.ResortType == resortType
        && e.RondeNummer == ronde);

        if (record == null) {
            return false;
        }

        record.DoelGroep = (dto.DoelGroep == "Geen")? null : dto.DoelGroep;
        record.MarketingKanaal = (dto.MarketingKanaal == "Geen")? null : dto.MarketingKanaal;
        record.PersoneelTraining = (dto.PersoneelTraining == "Geen")? null : dto.PersoneelTraining;
        record.Korting = dto.Korting;
        await _context.SaveChangesAsync();

        return true;
    }
}