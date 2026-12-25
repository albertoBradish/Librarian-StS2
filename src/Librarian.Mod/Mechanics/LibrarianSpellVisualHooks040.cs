using Librarian.LibrarianCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rooms;

namespace Librarian.Mechanics;

/// <summary>Native combat notifications, presentation only. No damage or targeting is changed.</summary>
#if LIBRARIAN_API_0113
public sealed class LibrarianSpellVisualHooks040 : RunModel
#else
public sealed class LibrarianSpellVisualHooks040 : SingletonModel
#endif
{
    public override bool ShouldReceiveCombatHooks => true;
#if !LIBRARIAN_API_0113
    public LibrarianSpellVisualHooks040()
    {
        MegaCrit.Sts2.Core.Modding.ModHelper.SubscribeForCombatStateHooks(Id.Entry, _ => [this]);
    }
#endif

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var actor = LibrarianGameApi.PlayingPlayer(cardPlay);
        if (actor.Character is LibrarianCharacter)
        {
            LibrarianSpineCastVfx.EnsureSubscribed();
            LibrarianSpellVisuals.CardPlayed(actor, cardPlay);
            LibrarianCardVfx050.Cast(cardPlay);
            // EarthCollapse calls CreatureCmd.Damage directly for its primary and splash.
            // Attacks routed through AttackCommand already have a native wind-up.
            bool directDamage = cardPlay.Card is Librarian.LibrarianCode.Cards.OrbAdvancedBasics.EarthCollapse;
            float lead = LibrarianSpineRuntime.Find(actor.Creature)?.RemainingLeadIn(cardPlay, directDamage) ?? 0;
            if (lead > 0 && LibrarianCardVfx050.Available(actor))
                return MegaCrit.Sts2.Core.Commands.Cmd.CustomScaledWait(lead * .5f, lead);
        }
        return Task.CompletedTask;
    }

    // Both fixed games call AfterDamageGiven for lethal results before removing the
    // recipient; AfterDamageReceived is skipped for a dead, fatally hit recipient.
    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer,
        DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (cardSource?.GetType().Name == "TreeRingBurst"
            && dealer == cardSource.Owner.Creature)
        {
            bool alreadyReleased = LibrarianCardRemasterVfx.Result(cardSource,target,result.Receiver);
            if (result.TotalDamage > 0 && !alreadyReleased)
                LibrarianSpineRuntime.React(cardSource.Owner, "TreeRingBurst");
            return Task.CompletedTask;
        }
        // Native Move marks attack-card/enemy attacks. Exclude direct HP loss,
        // relic/power damage, poison, and zero damage/immunity presentations.
        if ((props & ValueProp.Move) == 0 || (props & ValueProp.Unblockable) != 0)
            return Task.CompletedTask;
        if (cardSource?.Type == CardType.Attack
            && cardSource.Owner.Character is LibrarianCharacter && dealer == cardSource.Owner.Creature)
        {
            LibrarianCardRemasterVfx.Result(cardSource,target,result.Receiver);
            if (result.TotalDamage > 0)
            {
                LibrarianSpineCastVfx.ActualResult(cardSource);
                LibrarianCardVfx050.Impact(cardSource,result.Receiver,target);
            }
        }
        return Task.CompletedTask;
    }

    public override Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    { if (amount > 0) LibrarianSpineCastVfx.ActualResult(cardSource); return Task.CompletedTask; }
    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount > 0) LibrarianSpineCastVfx.ActualResult(cardSource);
        if (!LibrarianCardVisualRemaster.TryStatus(power, cardSource, amount) && amount > 0)
            LibrarianCardVfx050.Status(power, cardSource);
        return Task.CompletedTask;
    }
    public override Task AfterCardDrawn(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        LibrarianSpineRuntime.Find(card.Owner.Creature)?.CardDrawn(fromHandDraw, card.Owner.PlayerCombatState?.TurnNumber);
        LibrarianCardVfx050.Page(card.Owner, "draw", card.GetType().Name);
        return Task.CompletedTask;
    }
    public override Task AfterCombatVictory(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players)
            LibrarianSpineRuntime.Find(player.Creature)?.CombatVictory();
        return Task.CompletedTask;
    }
    public override Task AfterCardGeneratedForCombat(CardModel card, MegaCrit.Sts2.Core.Entities.Players.Player? creator)
    { LibrarianCardVfx050.Page(card.Owner, "generated", card.GetType().Name); return Task.CompletedTask; }
    public override Task AfterCardExhausted(PlayerChoiceContext context, CardModel card, bool causedByEthereal)
    { LibrarianCardVfx050.Page(card.Owner, "exhaust", card.GetType().Name); return Task.CompletedTask; }
}
