using Godot;
using Librarian.LibrarianCode.Cards.NativeBatch;
using Librarian.LibrarianCode.Cards.OrbAdvancedBasics;
using Librarian.LibrarianCode.Cards;
using Librarian.LibrarianCode.Cards.OrbBasics;
using Librarian.LibrarianCode.Cards.OrbUtility;
using Librarian.LibrarianCode.Cards.Stateful;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Librarian.Mechanics;

internal enum LibrarianSpineSocket { ScreenLeft, ScreenRight, Book }
internal readonly record struct LibrarianSpineSocketSample(Vector2 GlobalPosition, Vector2 GlobalDirection,
    long Generation, int TagBits, ulong Frame);
internal sealed record LibrarianSpineMotionProfile(string Semantic, LibrarianSpineSocket Socket);
internal sealed record LibrarianSpineVisualCue(Creature Creature, CardPlay Play, LibrarianSpineMotionProfile Profile,
    LibrarianSpineCueStage Stage, long Generation, int TagBits, long OccurrenceId,
    LibrarianSpineSettings Settings, LibrarianSpineSocketSample? Socket);

/// <summary>Explicit primary gestures from the implemented OnPlay operations. They never imply a result.</summary>
internal static class LibrarianSpineMotionProfiles
{
    private static readonly LibrarianSpineMotionProfile Attack = new("attack", LibrarianSpineSocket.ScreenRight);
    private static readonly LibrarianSpineMotionProfile Cast = new("cast", LibrarianSpineSocket.ScreenLeft);
    private static readonly LibrarianSpineMotionProfile Guard = new("cast_guard", LibrarianSpineSocket.ScreenLeft);
    private static readonly LibrarianSpineMotionProfile Transfer = new("cast_transfer", LibrarianSpineSocket.ScreenLeft);
    private static readonly LibrarianSpineMotionProfile Power = new("power", LibrarianSpineSocket.Book);

    private static readonly LibrarianSpineMotionProfile Quill = new("attack_flame", LibrarianSpineSocket.ScreenRight);
    private static readonly LibrarianSpineMotionProfile Needle = new("attack_stitch", LibrarianSpineSocket.ScreenRight);
    private static readonly LibrarianSpineMotionProfile Surf = new("attack_tide", LibrarianSpineSocket.ScreenRight);
    private static readonly LibrarianSpineMotionProfile Score = new("cast_score", LibrarianSpineSocket.ScreenLeft);

    internal static LibrarianSpineMotionProfile? Resolve(CardModel card) => card switch
    {
        FlameStrike => Quill,
        NeedleFlurry => Needle,
        TidalErosion => Surf,
        LifeSymphony => Score,
        ILibrarianCard when LibrarianCardMotionCatalog.ByCard.TryGetValue(card.GetType().Name, out var route) => route.Motion,
        LibrarianDefend => Guard,
        LonelyScroll => Transfer, // Loadable character card in older saves.
        _ => card.Type switch
        {
            CardType.Attack => Attack,
            CardType.Skill => Cast,
            CardType.Power => Power,
            _ => null
        }
    };

    internal static string BoneName(LibrarianSpineSocket socket) => socket switch
    {
        LibrarianSpineSocket.ScreenLeft => "spell_screen_left",
        LibrarianSpineSocket.ScreenRight => "spell_screen_right",
        _ => "spell_book"
    };
}
