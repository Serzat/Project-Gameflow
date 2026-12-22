using Gameflow.Api.Data;
using Gameflow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Gameflow.Api.Services;

// NIEUW: dezelfde vergrendeling voor rondeverwerking en beslissingen binnen deze backend.
public static class RondeSlot
{
    private static readonly SemaphoreSlim Slot = new(1, 1);
    public static async Task<IDisposable> NeemAsync(CancellationToken ct = default)
    {
        await Slot.WaitAsync(ct);
        return new Vrijgave();
    }
    private sealed class Vrijgave : IDisposable { public void Dispose() => Slot.Release(); }
}

public class SimulatieService(GameflowDb db, IEventService events, IDoelService doelen)
{
    // NIEUW: lees de actieve ronde uit de database, niet uit tijdelijk geheugen.
    public async Task<bool> ActiefAsync(int competitieId, int ronde, CancellationToken ct = default)
    {
        if (!await db.Competities.AnyAsync(c => c.Id == competitieId && !c.IsAfgesloten, ct)) return false;
        var r = await db.Rondes.AsNoTracking().FirstOrDefaultAsync(r => r.CompetitieId == competitieId && r.Nummer == ronde, ct);
        return r?.GestartOpUtc is DateTime gestart && DateTime.UtcNow < gestart.AddMinutes(r.DuurMinuten);
    }

    // Aanroepen onder RondeSlot. Een volgende ronde mag pas na succesvolle verwerking starten.
    public async Task VerwerkAfgelopenRondesAsync(int competitieId, CancellationToken ct)
    {
        bool standaardModus = await db.Competities.AnyAsync(c => c.Id == competitieId && c.Modus == "standaard", ct);
        var teams = await db.Teams.AsNoTracking().Include(t => t.Startprofiel).Where(t => t.CompetitieId == competitieId).ToListAsync(ct);
        if (teams.Count == 0) return;
        var rondes = (await db.Rondes.AsNoTracking().Where(r => r.CompetitieId == competitieId && r.GestartOpUtc.HasValue).OrderBy(r => r.Nummer).ToListAsync(ct))
            .Where(r => r.GestartOpUtc!.Value.AddMinutes(r.DuurMinuten) <= DateTime.UtcNow).ToList();
        foreach (var ronde in rondes)
        {
            int nummer = ronde.Nummer;
            if (await db.TeamStanden.CountAsync(t => t.CompetitieId == competitieId && t.RondeNummer == nummer, ct) == teams.Count) continue;
            // Alle standen en doelen van één ronde samen opslaan, of niets bij een fout.
            await using var transactie = await db.Database.BeginTransactionAsync(ct);
            foreach (var team in teams)
            {
                var p = team.Startwaarden ?? throw new InvalidOperationException("Startprofiel ontbreekt.");
                if (await db.TeamStanden.AnyAsync(t => t.CompetitieId == competitieId && t.ResortType == team.ResortType && t.RondeNummer == nummer, ct)) continue;
                var vorige = await db.TeamStanden.Where(t => t.CompetitieId == competitieId && t.ResortType == team.ResortType && t.RondeNummer < nummer)
                    .OrderByDescending(t => t.RondeNummer).FirstOrDefaultAsync(ct) ?? SimulatieBerekening.Start(p, competitieId);
                var historie = SimulatieBerekening.HistorieSamenstellen(
                    await db.beslissingen.AsNoTracking().Where(b => b.CompetitieId == competitieId && b.ResortType == team.ResortType && b.RondeNummer < nummer).ToListAsync(ct),
                    vorige);
                var beslissing = await db.beslissingen.AsNoTracking().FirstOrDefaultAsync(b => b.CompetitieId == competitieId && b.ResortType == team.ResortType && b.RondeNummer == nummer, ct);
                // Teamrollen: per onderdeel tellen alleen ingediende of goedgekeurde keuzes,
                // anders de standaardkeuzes voor dat onderdeel
                var standaard = SimulatieBerekening.Standaard(vorige, nummer);
                var gebruikt = beslissing is null ? standaard : SimulatieBerekening.Samenstellen(beslissing, standaard);
                if (standaardModus)
                {
                    // Gebruik bij een ontbrekende rol de werkelijke prijs en bezetting van het team.
                    var standen = await db.TeamStanden.AsNoTracking().Where(t => t.CompetitieId == competitieId &&
                        t.ResortType == team.ResortType && t.RondeNummer < nummer).ToListAsync(ct);
                    historie = ActieveHistorie(historie, standen, SimulatieBerekening.Start(p, competitieId));
                }
                var effecten = await events.GetEffectenVoorRondeAsync(team.ResortType, nummer, ct, competitieId);
                var stand = SimulatieBerekening.Bereken(p, vorige, gebruikt, historie, effecten, standaardModus);
                db.TeamStanden.Add(stand);
                await db.SaveChangesAsync(ct);
                if (standaardModus && (SimulatieBerekening.Passief(vorige, gebruikt, historie) ||
                    SimulatieBerekening.Vraagverlies(gebruikt, historie) > 0)) continue;
                await doelen.GetDoelenAsync(team.ResortType, nummer, SimulatieBerekening.Waarden(stand), ct, competitieId, true);
            }
            await transactie.CommitAsync(ct);
        }
    }

    // Server bepaalt kosten en valideert alle toegestane opties.
    public static List<Beslissingen> ActieveHistorie(List<Beslissingen> keuzes, List<TeamStand> standen, TeamStand start)
    {
        var actief = new List<Beslissingen>();
        foreach (var rij in keuzes.OrderBy(b => b.RondeNummer))
        {
            var voor = standen.FirstOrDefault(t => t.RondeNummer == rij.RondeNummer - 1) ?? start;
            var keuze = SimulatieBerekening.Samenstellen(rij, SimulatieBerekening.Standaard(voor, rij.RondeNummer));
            if (!SimulatieBerekening.Passief(voor, keuze, actief)) actief.Add(keuze);
        }
        return actief;
    }

    public async Task<string?> ValideerAsync(int competitieId, string type, int ronde, Beslissingen b, CancellationToken ct)
    {
        var team = await db.Teams.AsNoTracking().Include(t => t.Startprofiel).FirstOrDefaultAsync(t => t.CompetitieId == competitieId && t.ResortType == type, ct);
        var p = team?.Startwaarden;
        if (p is null || !await ActiefAsync(competitieId, ronde, ct)) return "Er is geen actieve ronde voor jouw team.";
        bool standaard = await db.Competities.AnyAsync(c => c.Id == competitieId && c.Modus == "standaard", ct);
        bool klein = standaard && SimulatieBerekening.KleineStart(p);
        if (!SimulatieBerekening.Prijzen(p).Contains(b.Kamerprijs) || (!SimulatieBerekening.Marketing.ContainsKey(b.MarketingBudget) && !(klein && b.MarketingBudget == 50)) ||
            b.AantalMedewerkers < 1 || b.AantalMedewerkers > 6 || !new[] { "Alle doelgroepen", "Jong volwassenen", "Ouderen" }.Contains(b.MarketingFocus) ||
            !SimulatieBerekening.Investeringen.ContainsKey(b.TypeInvestering) || !SimulatieBerekening.Maatregelen.ContainsKey(b.DuurzaamheidMaatregel) ||
            !SimulatieBerekening.Onderhoud.ContainsKey(b.OnderhoudsNiveau) || !SimulatieBerekening.Training.ContainsKey(SimulatieBerekening.Keuze(b.PersoneelTraining)) ||
            !new[] { "Geen", "gezinnen", "Studenten", "Particulieren" }.Contains(SimulatieBerekening.Keuze(b.DoelGroep)) ||
            !new[] { "Geen", "Instagram", "Facebook", "X", "Threads" }.Contains(SimulatieBerekening.Keuze(b.MarketingKanaal)) ||
            !new[] { 0, 10, 15, 20, 25 }.Contains(b.Korting ?? 0) ||
            !SimulatieBerekening.Energie.ContainsKey(SimulatieBerekening.Energiekeuze(b.Energiecontract)) ||
            !SimulatieBerekening.Gastenprogrammas.ContainsKey(SimulatieBerekening.Keuze(b.Gastenprogramma)) ||
            !SimulatieBerekening.Verdelingen.ContainsKey(b.BudgetVerdeling)) return "Een of meer keuzes zijn ongeldig.";
        var vorige = await db.TeamStanden.Where(t => t.CompetitieId == competitieId && t.ResortType == type && t.RondeNummer < ronde)
            .OrderByDescending(t => t.RondeNummer).FirstOrDefaultAsync(ct);
        int? kamers = klein ? (vorige?.AantalKamers ?? p.AantalKamers) : null;
        int huidigePloeg = vorige?.AantalMedewerkers ?? p.AantalMedewerkers;
        if (standaard && Math.Abs(b.AantalMedewerkers - huidigePloeg) > 2)
            return "Neem per ronde maximaal twee medewerkers aan of ontsla er maximaal twee.";
        if (standaard && ronde >= Spelopties.AantalRondes && b.AantalMedewerkers != huidigePloeg)
            return "In de laatste ronde kun je het personeelsbestand niet meer wijzigen.";
        if (b.ExtraKamers < 0 || b.ExtraKamers > 2 || (b.ExtraKamers > 0 &&
            (!standaard || ronde >= Spelopties.AantalRondes ||
             (vorige?.AantalKamers ?? p.AantalKamers) + b.ExtraKamers > SimulatieBerekening.KamerLimiet)))
            return "Kies maximaal twee extra kamers per ronde en tien in totaal. In de laatste ronde kun je niet bouwen.";
        // Teamrollen: alleen investeringen die echt meetelden gelden als "al gebouwd"
        var historie = SimulatieBerekening.HistorieSamenstellen(
            await db.beslissingen.AsNoTracking().Where(d => d.CompetitieId == competitieId && d.ResortType == type && d.RondeNummer < ronde).ToListAsync(ct),
            vorige ?? SimulatieBerekening.Start(p, competitieId));
        decimal budget = vorige?.Budget ?? p.Startbudget;
        b.InvesteringKosten = SimulatieBerekening.InvesteringKosten(b.TypeInvestering, historie);
        b.DuurzaamheidKosten = SimulatieBerekening.MaatregelKosten(b.DuurzaamheidMaatregel, historie, standaard, kamers);
        // Stap 5: de Resort manager verdeelt het vrije budget over Finance en People.
        // Elk onderdeel moet binnen zijn eigen deel blijven (samen dus ook binnen het budget).
        decimal vrij = Math.Max(0, budget);
        decimal financeDeel = Math.Round(vrij * SimulatieBerekening.Verdelingen[b.BudgetVerdeling], 0, MidpointRounding.AwayFromZero);
        decimal peopleDeel = vrij - financeDeel;
        decimal financeUit = SimulatieBerekening.FinanceUitgaven(b, historie, standaard, kamers);
        decimal peopleUit = SimulatieBerekening.PeopleUitgaven(b, standaard, huidigePloeg, klein);
        if (financeUit > financeDeel)
            return $"Finance & Operations geeft € {financeUit:0} uit, maar heeft € {financeDeel:0} van het budget ({b.BudgetVerdeling}). Verlaag de uitgaven of vraag de Resort manager om een andere verdeling.";
        if (peopleUit > peopleDeel)
            return $"People & Experience geeft € {peopleUit:0} uit, maar heeft € {peopleDeel:0} van het budget ({b.BudgetVerdeling}). Verlaag de uitgaven of vraag de Resort manager om een andere verdeling.";
        return null;
    }
}