using Gameflow.Api.Dtos;
using Gameflow.Api.Models;

namespace Gameflow.Api.Services;

// NIEUW: KPI-score (0-100) en dezelfde totaalscore voor ranglijst en feedback.
// Versie 2 (KPI-rekenmodel): normen winst 80% en budget 4 x startbudget, duurzaamheid 70.
public static class ScoreBerekening
{
    public static decimal Bereken(TeamStand t, StartprofielResponse p, bool standaardModus = false)
    {
        decimal Punten(decimal max, decimal verhouding) => max * Math.Clamp(verhouding, 0m, 1m);
        if (standaardModus)
        {
            // Alleen de vooruitgang boven het startprofiel levert punten op.
            decimal Groei(decimal max, decimal nu, decimal start, decimal norm) =>
                Punten(max, (nu - start) / Math.Max(1m, norm - start));
            // De oorspronkelijke capaciteit blijft de referentie, ook in de bouwronde.
            int capaciteit = p.AantalKamers * SimulatieBerekening.NachtenPerRonde;
            decimal startNachten = capaciteit * p.Bezettingsgraad / 100m;
            int nachten = t.GeboekteNachten ?? 0;
            bool klein = SimulatieBerekening.KleineStart(p);
            int eersteNorm = klein ? 60 : capaciteit;
            int tweedeNorm = klein ? 120 : capaciteit + SimulatieBerekening.NachtenPerRonde;
            return Math.Round(
                Groei(10, t.Budget, p.Startbudget, klein ? 7500 : 4 * p.Startbudget) +
                Groei(20, t.Winst, 0, klein ? 1800 : 0.8m * p.Startbudget) +
                Groei(5, t.Bezettingsgraad, p.Bezettingsgraad, 75) +
                Groei(5, nachten, startNachten, eersteNorm) +
                Groei(5, nachten, eersteNorm, tweedeNorm) +
                Groei(20, t.Gasttevredenheid, p.Gasttevredenheid, 100) +
                Groei(15, t.Personeelstevredenheid, p.Personeelstevredenheid, 100) +
                Groei(10, t.Duurzaamheidsscore, p.Duurzaamheidsscore, 70) +
                Groei(10, t.Marktaandeel, p.Marktaandeel, klein ? 5 : 2 * p.Marktaandeel), 1, MidpointRounding.AwayFromZero);
        }
        return Math.Round(
            Punten(15, t.Budget / Math.Max(1, 4 * p.Startbudget)) +
            Punten(20, t.Winst / Math.Max(1, 0.8m * p.Startbudget)) +
            Punten(15, t.Bezettingsgraad / 75m) +
            Punten(15, t.Gasttevredenheid / 100m) +
            Punten(10, t.Personeelstevredenheid / 100m) +
            Punten(10, t.Duurzaamheidsscore / 70m) +
            Punten(15, t.Marktaandeel / Math.Max(1, 2m * p.Marktaandeel)), 1, MidpointRounding.AwayFromZero);
    }

    public static decimal Totaal(decimal gemiddelde, int behaald, int totaal, bool standaardModus = false) =>
        Math.Round((standaardModus ? 0.6m : 0.4m) * gemiddelde + (standaardModus ? 0.4m : 0.6m) * (totaal == 0 ? 0 : 100m * behaald / totaal), 1, MidpointRounding.AwayFromZero);
}