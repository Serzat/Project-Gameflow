using System.Collections.Concurrent;

namespace Gameflow.Api.Services;

public interface IWoordspelService
{
    WoordspelStatusResponse StartSpel();
    (bool Ok, int StatusCode, string? Foutmelding, WoordspelStatusResponse? Status) Raad(RaadWoordRequest request);
}

public class WoordspelService : IWoordspelService
{
    private const int MaxFouten = 6;
    private static readonly ConcurrentDictionary<string, string> ActieveWoorden = new();

    private static readonly string[] Woorden =
    [
        "VERANTWOORDING",
        "ONDERHANDELING",
        "BESLISSINGSKADER",
        "VERDUURZAMING",
        "MARKTONDERZOEK",
        "RECEPTIEBALIE",
        "SEIZOENSDRUKTE",
        "AANSPRAKELIJK",
        "INVESTERINGSPLAN",
        "GASTVRIJHEID",
        "BEZETTINGSGRAAD",
        "KAMERPRIJZEN",
        "MEDEWERKERS",
        "ONTSPANNING",
        "ZWEMBADWATER",
        "STRANDPAVILJOEN",
        "WINTERSPORT",
        "CRUISESCHIP",
        "STADSWANDELING",
        "AANKOMSTHAL",
        "VERTREKTIJD",
        "RESERVERINGEN",
        "WELLNESSCENTRUM",
        "ZONNEBRIL",
        "KOKOSNOOT",
        "BOULEVARD",
        "EXCURSIE",
        "ALLINCLUSIVE",
        "HOOGSEIZOEN",
        "LAAGSEIZOEN",
        "MARKTAANDEEL",
        "CASHFLOW",
        "ONDERHOUD",
        "VERZEKERING",
        "CONCURRENTIE",
        "DOELGROEP",
        "CAMPAGNE",
        "AANBIEDING",
        "LOYALITEIT",
        "REVIEWS",
        "CONCIERGE",
        "BAGAGERUIMTE",
        "ONTBIJTBUFFET",
        "UITZICHT",
        "ZEELANDSCHAP",
        "BERGKAM",
        "HAVENKADE",
        "PLEINTERRAS",
        "REISBEGELEIDER",
        "TERUGKOPPELING"
    ];

    public WoordspelStatusResponse StartSpel()
    {
        var woord = Woorden[Random.Shared.Next(Woorden.Length)];
        var spelId = Guid.NewGuid().ToString("N");
        ActieveWoorden[spelId] = woord;

        return MaakStatus(spelId, woord, [], null);
    }

    public (bool Ok, int StatusCode, string? Foutmelding, WoordspelStatusResponse? Status) Raad(RaadWoordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SpelId) || !ActieveWoorden.TryGetValue(request.SpelId, out var geheimWoord))
            return (false, StatusCodes.Status404NotFound, "Spel niet gevonden of verlopen. Start een nieuw spel.", null);

        var geradenLetters = (request.GeradenLetters ?? [])
            .Select(l => (l ?? "").Trim().ToUpperInvariant())
            .Where(l => l.Length == 1 && char.IsLetter(l[0]))
            .Distinct()
            .ToList();

        // Hele woord in één keer raden
        if (!string.IsNullOrWhiteSpace(request.WoordPoging))
        {
            var poging = request.WoordPoging.Trim().ToUpperInvariant();
            if (poging == geheimWoord)
            {
                var alleLetters = geheimWoord.Select(c => c.ToString()).Distinct().ToList();
                ActieveWoorden.TryRemove(request.SpelId, out _);
                return (true, StatusCodes.Status200OK, null,
                    MaakStatus(request.SpelId, geheimWoord, alleLetters, "Hele woord goed geraden!", request.FoutPogingen));
            }

            var nieuweExtraFouten = request.FoutPogingen + 1;
            var statusFout = MaakStatus(request.SpelId, geheimWoord, geradenLetters, "Dat is niet het juiste woord.", nieuweExtraFouten);
            if (statusFout.Verloren)
                ActieveWoorden.TryRemove(request.SpelId, out _);

            return (true, StatusCodes.Status200OK, null, statusFout);
        }

        // Losse letter raden
        var letter = (request.Letter ?? "").Trim().ToUpperInvariant();
        if (letter.Length != 1 || !char.IsLetter(letter[0]))
            return (false, StatusCodes.Status400BadRequest, "Geef één geldige letter op.", null);

        if (!geradenLetters.Contains(letter))
            geradenLetters.Add(letter);

        var komtVoor = geheimWoord.Contains(letter[0]);
        var feedback = komtVoor
            ? $"Letter '{letter}' komt voor."
            : $"Letter '{letter}' zit niet in het woord.";

        var status = MaakStatus(request.SpelId, geheimWoord, geradenLetters, feedback, request.FoutPogingen);
        if (status.Gewonnen || status.Verloren)
            ActieveWoorden.TryRemove(request.SpelId, out _);

        return (true, StatusCodes.Status200OK, null, status);
    }

    private static WoordspelStatusResponse MaakStatus(
        string spelId,
        string geheimWoord,
        List<string> geradenLetters,
        string? feedback,
        int extraFouten = 0)
    {
        var set = geradenLetters
            .Where(l => l.Length == 1)
            .Select(l => char.ToUpperInvariant(l[0]))
            .ToHashSet();

        var vakjes = geheimWoord.Select((c, index) =>
        {
            var geraden = set.Contains(c);
            return new LetterVakje(
                Index: index,
                Letter: geraden ? c.ToString() : "",
                Geraden: geraden
            );
        }).ToList();

        var letterFouten = set.Count(c => !geheimWoord.Contains(c));
        var totaalFouten = letterFouten + extraFouten;
        var overigePogingen = Math.Max(0, MaxFouten - totaalFouten);
        var gewonnen = geheimWoord.All(c => set.Contains(c));
        var verloren = !gewonnen && overigePogingen == 0;

        return new WoordspelStatusResponse(
            SpelId: spelId,
            Lengte: geheimWoord.Length,
            Vakjes: vakjes,
            GeradenLetters: geradenLetters,
            FoutPogingen: extraFouten,
            OverigePogingen: overigePogingen,
            Feedback: feedback,
            Gewonnen: gewonnen,
            Verloren: verloren,
            Oplossing: verloren ? geheimWoord : null
        );
    }
}

public record RaadWoordRequest(
    string SpelId,
    string? Letter,
    string? WoordPoging,
    List<string>? GeradenLetters,
    int FoutPogingen = 0
);

public record LetterVakje(int Index, string Letter, bool Geraden);

public record WoordspelStatusResponse(
    string SpelId,
    int Lengte,
    List<LetterVakje> Vakjes,
    List<string> GeradenLetters,
    int FoutPogingen,
    int OverigePogingen,
    string? Feedback,
    bool Gewonnen,
    bool Verloren,
    string? Oplossing
);