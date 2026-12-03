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

    // De competitie waar het team nu in speelt (0 als er nog geen competitie is)
    public int HuidigeCompetitieId(string resortType) {
        return Spelronde.VindCompetitieVoorTeam(resortType)?.Id ?? 0;
    }

    // De competitie die de begeleider standaard ziet: de nieuwste (0 als er geen is)
    public int NieuwsteCompetitieId() {
        return SpelGegevens.Competities.OrderByDescending(c => c.Id).FirstOrDefault()?.Id ?? 0;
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

    // Slaat de beslissingen van een team in een ronde van een competitie op.
    // Bestaat die rij al, dan wordt hij bijgewerkt.
    public async Task PostData(int competitieId, string resortType, int ronde, BeslissingInputDto dto) {
        var beslissingen = await _context.beslissingen.FirstOrDefaultAsync(t => t.CompetitieId == competitieId
        && t.ResortType == resortType
        && t.RondeNummer == ronde);

        //Als beslissingen voor een team in een bepaalde ronde nog niet bestaan, dan moet de volledige input dto gebruikt worden om een volledige record in de database op te slaan.
        if (beslissingen == null) {
            beslissingen = new Beslissingen() {
                CompetitieId = competitieId,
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

    // Voor de begeleider: per resorttype de beslissingen van één ronde.
    // Een team dat nog niets heeft ingediend krijgt Ingediend = false.
    public async Task<BeslissingenOverzichtResponse> GetOverzichtAsync(int competitieId, int ronde) {
        var rijen = await _context.beslissingen
            .Where(b => b.CompetitieId == competitieId && b.RondeNummer == ronde)
            .ToListAsync();

        var competitieNaam = SpelGegevens.Competities.FirstOrDefault(c => c.Id == competitieId)?.Naam;

        var teams = Spelopties.ResortTypes
            .Select(type => {
                var b = rijen.FirstOrDefault(r => r.ResortType == type);

                if (b == null) {
                    return new TeamBeslissingResponse(type, false, null);
                }

                return new TeamBeslissingResponse(type, true, new BeslissingResponse(
                    b.Kamerprijs, b.MarketingBudget, b.MarketingFocus, b.AantalMedewerkers,
                    b.TypeInvestering, b.InvesteringKosten, b.DuurzaamheidMaatregel,
                    b.DuurzaamheidKosten, b.OnderhoudsNiveau,
                    b.DoelGroep, b.MarketingKanaal, b.PersoneelTraining, b.Korting));
            })
            .ToList();

        return new BeslissingenOverzichtResponse(competitieId, competitieNaam, ronde, Spelopties.AantalRondes, teams);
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
