using MegaCrit.Sts2.Core.Combat;
using Librarian.Core;
using Librarian.LibrarianCode.Character;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Librarian.LibrarianCode.Powers.Implemented;

public sealed class SeedburialPendingPower : ImplementedLibrarianPower
{
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
        => ResolveAtHandDraw(player, context);

    public void Schedule(LibrarianSession session, int value)
    {
        session.QueueNextTurn(this, async context =>
        {
            if (!Owner.Powers.Contains(this) || Owner.IsDead) return;
            Flash();
            await PowerCmd.ModifyAmount(context, this, -value, null, null);
            await Gain(context, session, OrbKind.Growth, value);
        });
    }
}

public sealed class DeepSeaPendingPower : ImplementedLibrarianPower
{
    public void Schedule(LibrarianSession session, int value)
    {
        session.QueueEndTurn(async context =>
        {
            if (!Owner.Powers.Contains(this) || Owner.IsDead) return;
            Flash();
            await PowerCmd.ModifyAmount(context, this, -value, null, null);
            await LibrarianRuntime.GainWaves(session, context, value, scheduled: true);
        }, preview => { if (Owner.Powers.Contains(this) && !Owner.IsDead) preview.Waves.AddScheduledEndTurnGain(preview.Orbs.OwnerTurn, value); });
    }
}

public sealed class LifeSymphonyPendingPower : ImplementedLibrarianPower, IOrbEndTurnListener
{
    public override Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
        => ResolveAtTurnEnd(context, side, participants, BeforeOrbSettlements);

    public async Task BeforeOrbSettlements(LibrarianSession session, PlayerChoiceContext context)
    {
        if (!BelongsTo(session) || Owner.IsDead) return;
        session.Orbs.QueueExtraSettlement(OrbSelector.Named(OrbKind.Growth, OrbScope.All), Amount, Id.ToString());
        Flash();
        await PowerCmd.Remove(this);
    }
}

public sealed class PracticeMakesPerfectPower : ImplementedLibrarianPower, IOrbEventListener
{
    // Orbit shows one countdown per copy. The description always uses the full interval.
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Remaining", 4m), new DynamicVar("Interval", 4m)];
    public override int DisplayAmount => DynamicVars["Remaining"].IntValue;

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (cardSource is Librarian.LibrarianCode.Cards.PracticeMakesPerfect practice)
            DynamicVars["Remaining"].BaseValue = DynamicVars["Interval"].BaseValue = practice.DynamicVars["Interval"].IntValue;
        return base.BeforeApplied(target, amount, applier, cardSource);
    }

    private bool Advance()
    {
        int next = DisplayAmount - 1;
        DynamicVars["Remaining"].BaseValue = next == 0 ? DynamicVars["Interval"].IntValue : next;
        InvokeDisplayAmountChanged();
        if (next == 0) Flash();
        return next == 0;
    }

    public async Task OnOrbEvent(LibrarianSession session, PlayerChoiceContext context, OrbEvent change)
    {
        if (!OwnEvent(session, change) || !LibrarianChannelEvents.IsSuccessfulChannel(session, change)) return;
        // Keep one energy gain when multiple independent counters finish on the same channel.
        if (Owner.Powers.OfType<PracticeMakesPerfectPower>().FirstOrDefault() != this) return;
        int energy = 0;
        foreach (var copy in Owner.Powers.OfType<PracticeMakesPerfectPower>().ToArray())
            if (copy.Advance()) energy++;
        if (energy > 0)
        {
            int? before = session.Player.PlayerCombatState?.Energy;
            await PlayerCmd.GainEnergy(energy, session.Player);
            if (before is { } previous && session.Player.PlayerCombatState?.Energy > previous)
                LibrarianCardVisualRemaster.SuccessfulEnergy(session.Player, "PracticeMakesPerfect");
        }
    }
}

public sealed class ToBeContinuedPower : ImplementedLibrarianPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (Owner.Player != player || Owner.IsDead) return;
        int count = Amount;
        if (count <= 0) return;
        Flash();
        // Finish every stacked draw before presenting the one combined choice.
        // Native draw limits and selection of all remaining cards still apply.
        await CardPileCmd.Draw(context, count, player);
        if (Owner.IsDead) return;
        var prefs = new CardSelectorPrefs(new LocString("card_selection", "LIBRARIAN_TO_BE_CONTINUED"), count);
        var selected = await CardSelectCmd.FromHand(context, player, prefs, null, this);
        bool reacted = false;
        foreach (var card in selected)
        {
            if (card.Pile?.Type != PileType.Hand) continue;
            bool moved = await LibrarianBottomPlay041.MoveToBottomAsync(context, card, "ToBeContinued");
            if (moved && !reacted)
            {
                reacted = true;
                LibrarianCardVisualRemaster.React(player, "ToBeContinued");
            }
        }
    }
}

public sealed class EndlessTidePower : ImplementedLibrarianPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (player != Owner.Player || Owner.IsDead || player.Character is not LibrarianCharacter) return;
        Flash();
        var session = LibrarianRuntime.Get(player);
        await Gain(context, session, OrbKind.Tide, 1);
    }
}
