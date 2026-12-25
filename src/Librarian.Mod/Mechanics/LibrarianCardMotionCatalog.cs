using System.Text.Json;

namespace Librarian.Mechanics;

internal sealed record LibrarianCardMotion(LibrarianSpineMotionProfile Motion, float ReleaseSeconds,
    bool AttackRelease, bool Power, bool Draw, string? Reaction, bool RepeatedAttack);

internal static class LibrarianCardMotionCatalog
{
    internal static readonly IReadOnlyDictionary<string, LibrarianCardMotion> ByCard = Load();
    internal static readonly IReadOnlyDictionary<string, LibrarianCardMotion> ByClip =
        ByCard.Values.ToDictionary(route => route.Motion.Semantic, StringComparer.Ordinal);
    internal static IEnumerable<string> Semantics =>
        ByClip.Keys.Concat(ByCard.Values.Select(route => route.Reaction).OfType<string>());

    internal static bool RepeatsOnHit(string card) => ByCard.TryGetValue(card, out var route) && route.RepeatedAttack;
    internal static bool IsPower(string clip) => ByClip.TryGetValue(clip, out var route) && route.Power;
    internal static bool ShapesDraw(string clip) => ByClip.TryGetValue(clip, out var route) && route.Draw;

    private static Dictionary<string, LibrarianCardMotion> Load()
    {
        using var input = typeof(LibrarianCardMotionCatalog).Assembly.GetManifestResourceStream("Librarian.CardMotions.json")
            ?? throw new InvalidDataException("Missing authored card motion routes.");
        using var document = JsonDocument.Parse(input);
        var routes = new Dictionary<string, LibrarianCardMotion>(StringComparer.Ordinal);
        foreach (var row in document.RootElement.EnumerateArray())
        {
            string card = row.GetProperty("card").GetString()!;
            string clip = "card/" + card;
            var socket = Enum.Parse<LibrarianSpineSocket>(row.GetProperty("socket").GetString()!);
            float release = row.GetProperty("release_seconds").GetSingle();
            bool attackRelease = row.GetProperty("release_event").GetString() == "attack_release";
            bool power = row.GetProperty("kind").GetString() == "power";
            bool draw = row.TryGetProperty("draw_gesture", out var pages) && pages.GetBoolean();
            string? reaction = row.TryGetProperty("reaction", out var follow) ? follow.GetString() : null;
            bool repeatedAttack = row.TryGetProperty("repeat_on_hit", out var repeats) && repeats.GetBoolean();
            if (repeatedAttack && reaction is null) throw new InvalidDataException("Hit reaction is missing for " + card);
            routes.Add(card, new(new(clip, socket), release, attackRelease, power, draw, reaction, repeatedAttack));
        }
        return routes;
    }
}
