using HarmonyLib;
using System.Runtime.CompilerServices;
using Librarian.LibrarianCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;

namespace Librarian.Mechanics;

/// <summary>Card play history and effect adaptation for foreign owners.</summary>
public static class LibrarianCrossCharacter040
{
    private sealed class ForeignHistory
    {
        internal CardModel? Last;
        internal readonly Dictionary<CardPlay, CardModel> Pending = new();
    }
    private static readonly ConditionalWeakTable<PlayerCombatState, ForeignHistory> Histories = new();

    public static CardModel? LastPlayed(Player player)
    {
        if (player.Character is LibrarianCharacter)
            return LibrarianRuntime.TryGet(player, out var session) ? session?.LastPlayedSnapshot : null;
        return player.PlayerCombatState is { } combat && Histories.TryGetValue(combat, out var history) ? history.Last : null;
    }

    internal static void RecordBefore(CardPlay play)
    {
        var player = play.Card.Owner;
        if (player.Character is LibrarianCharacter || player.PlayerCombatState is not { } combat) return;
        bool alreadyTracking = Histories.TryGetValue(combat, out var history);
        if (!alreadyTracking && !player.Deck.Cards.Concat(combat.AllCards).Any(c => c.Id.Entry == "LIBRARIAN-TRANSCRIBE")) return;
        history ??= Histories.GetValue(combat, _ => new ForeignHistory());
        history.Pending[play] = (CardModel)play.Card.ClonePreservingMutability();
    }

    internal static void RecordAfter(CardPlay play)
    {
        if (play.Card.Owner.PlayerCombatState is { } combat && Histories.TryGetValue(combat, out var history) &&
            history.Pending.Remove(play, out var snapshot)) history.Last = snapshot;
    }

    private static string ShortId(CardModel card) => card.Id.Entry.Replace("LIBRARIAN-", "", StringComparison.Ordinal);
    private static readonly HashSet<string> ForeignAdaptedCards = new(StringComparer.Ordinal)
    {
        "ASHEN_BLOW", "BOOK_BURNING", "BURN_ROOTS", "CHANNEL_FLOW", "COOLDOWN", "DAM_BREAK",
        "DROUGHT_EDICT", "DRY_BRANCH_SEARCH", "EMBER_RECKONING", "FIRE_INSCRIPTION",
        "FLAME_BURST", "FLAME_STRIKE", "GAP_NEEDLE", "IGNITE", "NEEDLE_FLURRY", "OUT_OF_CONTEXT",
        "OVERLOAD_BURN", "QUIET_EMBERS", "READ_WIDELY", "RESIDUAL_WARMTH", "RIDGE_WARD", "ROOTBIND",
        "SCATTERED_FLAMES", "SEAL_AWAY", "SEEDBURIAL_STRIKE", "SEVER_CURRENT", "SONG_OF_ICE_AND_FIRE",
        "SPROUTING_BULWARK", "SPROUTING_SEED", "STEAM_BLAST", "TIDAL_EROSION", "TIDAL_GRAVITY",
        "TIDAL_STRIKE", "VINE_SHIELD", "ZERO_SEARCH"
    };

    private static readonly HashSet<string> ForeignBlanks = new(StringComparer.Ordinal)
    {
        "REIGNITE", "RENEWAL", "BURN_THE_RIVER", "CROP_ROTATION",
        "ETERNAL_GRIMOIRE", "NOURISHING_LIFE", "LIFE_SYMPHONY",
        "AFFORESTATION", "ANCIENT_CATALOG", "ANCIENT_SPARK", "BLAZING_CHAPTER", "BURNING_PAGES",
        "COLD_FLAME", "DRAW_BRANCH", "EMBER_BOOKMARK", "FOREST_WALL",
        "LIFELINE", "LONELY_SCROLL", "MULTIPLE_ERUPTION", "MULTIPLAYER_PLACEHOLDER_A",
        "OVERLIMIT_FORM", "PRACTICE_MAKES_PERFECT", "RE_READ", "RING_CURRICULUM", "SEDIMENTATION",
        "SHIFTING_PAGES", "SPACETIME_TWIST", "SPARK", "STUDY_NOTES", "THORN_BURST",
        "THREEFOLD_UNITY", "TIDAL_MARK", "TRICKLE", "WATER_SPIRIT", "WAVE_CURTAIN"
    };

    internal static bool IsForeignBlank(CardModel card) => ForeignBlanks.Contains(ShortId(card));

    internal static bool NeedsForeignAdaptation(CardModel card) =>
        ForeignAdaptedCards.Contains(ShortId(card)) || IsForeignBlank(card);

}

[HarmonyPatch(typeof(ColorfulPhilosophers), "get_CardPoolColorOrder")]
internal static class LibrarianOrangeOption040
{
    [HarmonyPostfix] private static void Postfix(ref IEnumerable<CardPoolModel> __result) =>
        __result = __result.Append(ModelDb.CardPool<LibrarianCardPool>()).Distinct().ToArray();
}

/// <summary>Record copied-card history without allocating a Librarian session, orbs, or Block ledger.</summary>
[HarmonyPatch(typeof(LibrarianCombatHooks), nameof(LibrarianCombatHooks.BeforeCardPlayed))]
internal static class LibrarianForeignHistory040
{
    [HarmonyPrefix] private static void Prefix(CardPlay cardPlay)
        => LibrarianCrossCharacter040.RecordBefore(cardPlay);
}

[HarmonyPatch(typeof(LibrarianCombatHooks), nameof(LibrarianCombatHooks.AfterCardPlayed))]
internal static class LibrarianForeignHistoryAfter040
{
    [HarmonyPostfix] private static void Postfix(CardPlay cardPlay) => LibrarianCrossCharacter040.RecordAfter(cardPlay);
}
