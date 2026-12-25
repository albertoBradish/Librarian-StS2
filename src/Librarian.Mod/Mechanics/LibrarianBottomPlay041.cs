using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Librarian.Mechanics;

/// <summary>
/// Shared bottom-card protocol. Empty bottom reads normally do not shuffle.
/// ReadBackward explicitly opts into native shuffling before its one read in v0.4.3.
/// Top draws use the native draw command and its normal shuffle behavior.
/// </summary>
public static class LibrarianBottomPlay041
{
    private static readonly Dictionary<CardModel, int> BottomPlays = new();
    internal static bool IsPlayingFromBottom(CardModel card) => BottomPlays.ContainsKey(card);
    /// <summary>v043 ReadBackward alone follows Havoc's empty-pile shuffle, then reads the bottom once.</summary>
    public static async Task<BottomPlayResult> ReadBackwardAsync(PlayerChoiceContext context, Player player)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead) return BottomPlayResult.Empty;
        await CardPileCmd.ShuffleIfNecessary(context, player);
        return await TryPlayBottomForSourceAsync(context, player, "ReadBackward");
    }
    /// <summary>Card is the moved instance. Played reports a native autoplay start for that instance.</summary>
    public sealed record BottomPlayResult(CardModel? Card, bool Played)
    {
        public static BottomPlayResult Empty { get; } = new(null, false);
    }

    public sealed record TopThenBottomResult(
        IReadOnlyList<CardModel> TopDrawn,
        CardModel? BottomTaken);

    public sealed record EndTurnBottomSnapshot(CardModel? MainstemCard, int FuelLayers);

    /// <summary>
    /// BurnTheRiver is the stable model class for 干流燃卷.  The class-name check
    /// keeps this shared scheduler independent of the card aggregate file owned
    /// by agent A while preserving old-save model identity.
    /// </summary>
    public static bool IsMainstem(CardModel card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.GetType().Name == "BurnTheRiver";
    }

    /// <summary>Snapshots only the entry bottom card and Fuel layers, before any await.</summary>
    public static EndTurnBottomSnapshot CaptureEndTurnSnapshot(Player player, int fuelLayers)
    {
        ArgumentNullException.ThrowIfNull(player);
        CardModel? bottom = PeekBottom(player);
        return new(bottom is not null && IsMainstem(bottom) ? bottom : null,
            Math.Max(0, fuelLayers));
    }

    public static CardModel? PeekBottom(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return PileType.Draw.GetPile(player).Cards.LastOrDefault();
    }

    internal static bool MayAutoPlayAtEndTurn(Player player) =>
        PeekBottom(player) is { } card && (IsMainstem(card) ||
            player.Creature.GetPower<Librarian.LibrarianCode.Powers.Implemented.FuelTheFirePower>() is { Amount: > 0 });

    /// <summary>
    /// Plays exactly the card currently at the draw-pile bottom.  The card is
    /// selected once; effects that alter the draw pile while it resolves do not
    /// trigger another bottom-card lookup.  Existing ExhaustOnNextPlay state is
    /// preserved unless the caller explicitly requests forced Exhaust.
    /// </summary>
    public static Task<BottomPlayResult> TryPlayBottomAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        bool forceExhaust = false)
        => TryPlayBottomForSourceAsync(choiceContext, player, null, forceExhaust);

    private static async Task<BottomPlayResult> TryPlayBottomForSourceAsync(
        PlayerChoiceContext choiceContext, Player player, string? visualSource, bool forceExhaust = false)
    {
        ArgumentNullException.ThrowIfNull(choiceContext);
        ArgumentNullException.ThrowIfNull(player);
        CardModel? card = PeekBottom(player);
        if (card is null || CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return BottomPlayResult.Empty;

        CardPileAddResult moved = await CardPileCmd.Add(card, PileType.Play);
        if (!moved.success)
            return BottomPlayResult.Empty;
        LibrarianCardVfx050.Page(player, "bottom-read", visualSource ?? card.GetType().Name);
        bool addedForceExhaust = forceExhaust && !card.ExhaustOnNextPlay;
        if (addedForceExhaust)
            card.ExhaustOnNextPlay = true;

        // Autoplay can return after native rejection, and a lethal play can
        // clear combat history before it returns. Observe the start as it is recorded.
        var history = CombatManager.Instance.History;
        bool played = false;
        void ObservePlayStart()
        {
            if (!played && history.Entries.LastOrDefault() is CardPlayStartedEntry entry &&
                entry.CardPlay.IsAutoPlay && ReferenceEquals(entry.CardPlay.Card, card))
            {
                played = true;
                if (visualSource == "FuelTheFire") LibrarianCardVisualRemaster.React(player, visualSource);
            }
        }

        BottomPlays[card] = BottomPlays.GetValueOrDefault(card) + 1;
        history.Changed += ObservePlayStart;
        try { await LibrarianGameApi.AutoPlay(choiceContext, player, card); }
        finally
        {
            history.Changed -= ObservePlayStart;
            if (--BottomPlays[card] == 0) BottomPlays.Remove(card);
            // Native rejection can exhaust the card without consuming the temporary flag.
            if (addedForceExhaust && !played)
                card.ExhaustOnNextPlay = false;
        }
        return new(card, played);
    }

    /// <summary>Plays the snapshotted entry card only if it is still the bottom instance.</summary>
    public static async Task<BottomPlayResult> TryPlayExpectedBottomAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if (!ReferenceEquals(PeekBottom(player), expected)) return BottomPlayResult.Empty;
        return await TryPlayBottomForSourceAsync(choiceContext, player, IsMainstem(expected) ? "BurnTheRiver" : null);
    }

    /// <summary>
    /// Executes the single-entry Mainstem check, followed by the fixed number of
    /// Fuel layers. Each Fuel iteration re-reads the current bottom card; newly
    /// gained Fuel layers cannot extend this snapshot.
    /// </summary>
    public static async Task ResolveEndTurnBottomStageAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        EndTurnBottomSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.MainstemCard is { } mainstem)
            await TryPlayExpectedBottomAsync(choiceContext, player, mainstem);
        for (int layer = 0; layer < snapshot.FuelLayers; layer++)
        {
            if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead) break;
            await CardPileCmd.ShuffleIfNecessary(choiceContext, player);
            await TryPlayBottomForSourceAsync(choiceContext, player, "FuelTheFire");
        }
    }

    /// <summary>Moves the selected card into the player's hand without re-reading or shuffling the draw pile.</summary>
    public static async Task<CardModel?> TakeBottomIntoHandAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        bool retainForNextTurn = false)
    {
        ArgumentNullException.ThrowIfNull(choiceContext);
        ArgumentNullException.ThrowIfNull(player);
        CardModel? card = PeekBottom(player);
        if (card is null || CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return null;
        CardPileAddResult moved = await CardPileCmd.Add(card, PileType.Hand);
        if (!moved.success)
            return null;
        LibrarianCardVfx050.Page(player, "bottom-read", card.GetType().Name);
        if (retainForNextTurn)
        {
            card.GiveSingleTurnRetain();
            LibrarianRuntime.MarkEndTurnHandCard(card);
        }
        return card;
    }

    /// <summary>
    /// Executes the exact order needed by 对页: native top draws complete first,
    /// then one current bottom card is taken.  The helper does not move a caller's
    /// own Play card; callers must move that instance to Draw.Bottom after this
    /// operation has completed.
    /// </summary>
    public static async Task<TopThenBottomResult> DrawTopThenTakeBottomAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        int topCount,
        bool retainForNextTurn = false)
    {
        if (topCount < 0)
            throw new ArgumentOutOfRangeException(nameof(topCount));
        ArgumentNullException.ThrowIfNull(choiceContext);
        ArgumentNullException.ThrowIfNull(player);
        IEnumerable<CardModel> drawn = topCount == 0
            ? Array.Empty<CardModel>()
            : await CardPileCmd.Draw(choiceContext, topCount, player);
        CardModel[] top = drawn.ToArray();
        if (retainForNextTurn)
            foreach (CardModel card in top)
            {
                card.GiveSingleTurnRetain();
                LibrarianRuntime.MarkEndTurnHandCard(card);
            }
        CardModel? bottom = await TakeBottomIntoHandAsync(choiceContext, player, retainForNextTurn);
        return new(top, bottom);
    }

    /// <summary>Moves an existing combat card to the draw-pile bottom.</summary>
    public static Task<bool> MoveToBottomAsync(PlayerChoiceContext choiceContext, CardModel card)
        => MoveToBottomAsync(choiceContext, card, null);

    internal static async Task<bool> MoveToBottomAsync(PlayerChoiceContext choiceContext, CardModel card, string? visualSource)
    {
        ArgumentNullException.ThrowIfNull(choiceContext);
        ArgumentNullException.ThrowIfNull(card);
        if (card.Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return false;
        CardPileAddResult moved = await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
        if (moved.success)
        {
            LibrarianCardVfx050.Page(card.Owner, "bottom-return", visualSource ?? card.GetType().Name);
        }
        return moved.success;
    }

    /// <summary>Marks one newly obtained hand card, leaving all pre-existing hand cards untouched.</summary>
    public static void RetainOnlyThisCard(CardModel card)
    {
        ArgumentNullException.ThrowIfNull(card);
        card.GiveSingleTurnRetain();
        LibrarianRuntime.MarkEndTurnHandCard(card);
    }

}
