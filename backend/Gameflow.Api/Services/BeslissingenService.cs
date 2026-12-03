using Microsoft.EntityFrameworkCore;
using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Gameflow.Api.Dtos;

namespace Gameflow.Api.Services;

public class BeslissingenService {
    private readonly GameflowDb _context;

    public BeslissingenService(GameflowDb context) {
        _context = context;
    }

    // De huidige ronde van een team. Zelfde regel als op het overzicht:
    // eerst de competitie, anders de laatste TeamStand, anders ronde 1.
    public async Task<int> HuidigeRondeAsync(string resortType) {
        var ronde = Spelronde.HuidigeRondeVoorTeam(resortType);
        if (ronde.HasValue) {
            return ronde.Value;
        }

        var laatsteStand = await _context.TeamStanden
            .Where(t => t.ResortType == resortType)
            .OrderByDescending(t => t.RondeNummer)
            .FirstOrDefaultAsync();

        return laatsteStand?.RondeNummer ?? 1;
    }

    // Slaat de beslissingen van een team in een ronde op.
    // Bestaat er al een rij voor dat team en die ronde, dan wordt die bijgewerkt.
    public async Task PostData(string resortType, int ronde, BeslissingInputDto dto) {
        var beslissingen = await _context.beslissingen.FirstOrDefaultAsync(t => t.ResortType == resortType
        && t.RondeNummer == ronde);

        //Als beslissingen voor een team in een bepaalde ronde nog niet bestaan, dan moet de volledige input dto gebruikt worden om een volledige record in de database op te slaan.
        if (beslissingen == null) {
            beslissingen = new Beslissingen() {
                ResortType = resortType,
                RondeNummer = ronde
                beslissingen.Kamerprijs = dto.Kamerprijs;
                beslissingen.MarketingBudget = dto.MarketingBudget;
                beslissingen.MarketingFocus = dto.MarketingFocus;
                beslissingen.AantalMedewerkers = dto.AantalMedewerkers;
                beslissingen.TypeInvestering = dto.TypeInvestering;
                beslissingen.InvesteringKosten = dto.InvesteringKosten;
                beslissingen.DuurzaamheidMaatregel = dto.DuurzaamheidMaatregel;
                beslissingen.DuurzaamheidKosten = dto.DuurzaamheidKosten;
                beslissingen.OnderhoudsNiveau = dto.OnderhoudsNiveau;
            };

            _context.beslissingen.Add(beslissingen);
        }

        beslissingen.Kamerprijs = dto.Kamerprijs;
        beslissingen.MarketingBudget = dto.MarketingBudget;
        beslissingen.MarketingFocus = dto.MarketingFocus;
        beslissingen.AantalMedewerkers = dto.AantalMedewerkers;
        beslissingen.TypeInvestering = dto.TypeInvestering;
        beslissingen.InvesteringKosten = dto.InvesteringKosten;
        beslissingen.DuurzaamheidMaatregel = dto.DuurzaamheidMaatregel;
        beslissingen.DuurzaamheidKosten = dto.DuurzaamheidKosten;
        beslissingen.OnderhoudsNiveau = dto.OnderhoudsNiveau;

        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteData(int id) {
        var record = await _context.beslissingen.FindAsync(id);

        if (record == null) {
            return false;
        }

        _context.beslissingen.Remove(record);
        await _context.SaveChangesAsync();
        return true;
    }
}
