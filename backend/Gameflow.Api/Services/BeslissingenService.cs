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
    public async Task<int> HuidigeCompetitieIdAsync(string resortType) {
        var competitie = await Spelronde.VindCompetitieVoorTeamAsync(_context, resortType);
        return competitie?.Id ?? 0;
    }

    // De competitie die de begeleider standaard ziet: de nieuwste (0 als er geen is)
    public async Task<int> NieuwsteCompetitieIdAsync() {
        var competitie = await Spelronde.NieuwsteCompetitieAsync(_context);
        return competitie?.Id ?? 0;
    }

    // De huidige ronde van een team. Zelfde regel als op het overzicht:
    // eerst de competitie, anders de laatste TeamStand, anders ronde 1.
    public async Task<int> HuidigeRondeAsync(string resortType) {
        var ronde = await Spelronde.HuidigeRondeVoorTeamAsync(_context, resortType);
        if (ronde.HasValue) {
            return ronde.Value;
        }

        // Geen competitie: alleen de standen zonder competitie (CompetitieId 0) tellen mee
        var laatsteStand = await _context.TeamStanden
            .Where(t => t.CompetitieId == 0 && t.ResortType == resortType)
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

        if (beslissingen == null) {
            beslissingen = new Beslissingen() {
                CompetitieId = competitieId,
                ResortType = resortType,
                RondeNummer = ronde,
                Kamerprijs = dto.Kamerprijs,
                MarketingBudget = dto.MarketingBudget,
                MarketingFocus = dto.MarketingFocus,
                AantalMedewerkers = dto.AantalMedewerkers,
                TypeInvestering = dto.TypeInvestering,
                InvesteringKosten = dto.InvesteringKosten,
                DuurzaamheidMaatregel = dto.DuurzaamheidMaatregel,
                DuurzaamheidKosten = dto.DuurzaamheidKosten,
                OnderhoudsNiveau = dto.OnderhoudsNiveau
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

        var competitieNaam = await _context.Competities
            .Where(c => c.Id == competitieId)
            .Select(c => c.Naam)
            .FirstOrDefaultAsync();

        var types = await _context.Teams.Where(t => t.CompetitieId == competitieId).Select(t => t.ResortType).ToArrayAsync();
        var teams = (types.Length == 0 ? Spelopties.ResortTypes : types)
            .Select(type => {
                var b = rijen.FirstOrDefault(r => r.ResortType == type);

                if (b == null) {
                    return new TeamBeslissingResponse(type, false, null);
                }

                return new TeamBeslissingResponse(type, true, new BeslissingResponse(
                    b.Kamerprijs, b.MarketingBudget, b.MarketingFocus, b.AantalMedewerkers,
                    b.TypeInvestering, b.InvesteringKosten, b.DuurzaamheidMaatregel,
                    b.DuurzaamheidKosten, b.OnderhoudsNiveau,
                    b.DoelGroep, b.MarketingKanaal, b.PersoneelTraining, b.Korting,
                    b.BudgetVerdeling, b.Energiecontract, b.Gastenprogramma, b.ExtraKamers));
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