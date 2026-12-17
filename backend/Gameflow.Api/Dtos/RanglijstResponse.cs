namespace Gameflow.Api.Dtos;

// Alles wat de ranglijstpagina nodig heeft
public record RanglijstResponse(int Ronde, int AantalRondes, List<RanglijstTeam> Teams);

// Eén regel in de ranglijst (zelfde namen als in ranglijst.jsx)
public record RanglijstTeam(
    string Naam,
    decimal Score,
    int Bezetting,
    int Gast,
    int Duurzaam,
    decimal Trend,      // verschil in score met de vorige ronde
    bool Eigen,
    int BehaaldeDoelen, int TotaalDoelen, decimal GemiddeldeKpi, string ResortType,
    decimal Winst,     // winst van de laatste ronde (telt het zwaarst mee in de KPI-score)
    int? VorigePlek = null); // plek na de vorige ronde, voor de pijltjes (null in ronde 1)
