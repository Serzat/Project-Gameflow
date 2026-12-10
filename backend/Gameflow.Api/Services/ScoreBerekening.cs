using Gameflow.Api.Dtos;
using Gameflow.Api.Models;

namespace Gameflow.Api.Services;

// NIEUW: KPI-score (0-100) en dezelfde totaalscore voor ranglijst en feedback.
// Versie 2 (KPI-rekenmodel): normen winst 80% en budget 4 x startbudget, duurzaamheid 70.
public static class ScoreBerekening
{
    public static decimal Bereken(TeamStand t, StartprofielResponse p)
    {
        decimal Punten(decimal max, decimal verhouding) => max * Math.Clamp(verhouding, 0m, 1m);
        return Math.Round(
            Punten(15, t.Budget / Math.Max(1, 4 * p.Startbudget)) +
            Punten(20, t.Winst / Math.Max(1, 0.8m * p.Startbudget)) +
            Punten(15, t.Bezettingsgraad / 75m) +
            Punten(15, t.Gasttevredenheid / 100m) +
            Punten(10, t.Personeelstevredenheid / 100m) +
            Punten(10, t.Duurzaamheidsscore / 70m) +
            Punten(15, t.Marktaandeel / Math.Max(1, 2m * p.Marktaandeel)), 1, MidpointRounding.AwayFromZero);
    }

    public static decimal Totaal(decimal gemiddelde, int behaald, int totaal) =>
        Math.Round(0.4m * gemiddelde + 0.6m * (totaal == 0 ? 0 : 100m * behaald / totaal), 1, MidpointRounding.AwayFromZero);
}