using System.Reflection;
using Librarian.Core;
using Librarian.LibrarianCode.Powers.Implemented;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;
#if !LIBRARIAN_API_0113
using MegaCrit.Sts2.Core.Models.Singleton;
#endif

namespace Librarian.Mechanics;

/// <summary>Read-only adapters for native turn-end Block. Never execute live hooks or orb getters.</summary>
internal static class LibrarianNativeBlockPreview
{
    private static readonly string[] EndHooks = ["BeforeSideTurnEndVeryEarly", "BeforeSideTurnEndEarly",
        "BeforeSideTurnEnd", "AfterSideTurnEnd", "AfterSideTurnEndLate", "BeforeFlush", "BeforeFlushLate", "AfterFlush"];
    private static readonly string[] BlockHooks = ["ModifyBlockAdditive", "ModifyBlockMultiplicative",
        "BeforeBlockGained", "AfterBlockGained", "AfterModifyingBlockAmount"];
    private static readonly string[] DamageHooks = ["ModifyDamageAdditive", "ModifyDamageMultiplicative", "ModifyDamageMultiplicativeLate", "ModifyDamageCap",
        "ModifyHpLostBeforeOsty", "ModifyHpLostBeforeOstyLate", "ModifyHpLostAfterOsty", "ModifyHpLostAfterOstyLate",
        "ModifyPreBlockDamageTarget", "ModifyUnblockedDamageTarget", "BeforeDamageReceived", "AfterDamageGiven", "AfterDamageReceived", "AfterDamageReceivedLate",
        "AfterCurrentHpChanged", "AfterBlockBroken", "AfterModifyingDamageAmount", "AfterModifyingHpLostBeforeOsty",
        "AfterModifyingHpLostAfterOsty"];
    private static readonly string[] OrbHooks = ["ModifyOrbValue", "ModifyOrbPassiveTriggerCounts", "AfterModifyingOrbPassiveTriggerCount"];
    private static readonly string[] DeathHooks = ["BeforeDeath", "AfterDeath", "AfterDiedToDoom", "AfterPreventingDeath",
        "ShouldDie", "ShouldDieLate", "ShouldCreatureBeRemovedFromCombatAfterDeath"];
    private static readonly HashSet<Type> PassiveModifiers = [typeof(DexterityPower), typeof(FrailPower),
        typeof(NoBlockPower), typeof(FastenPower), typeof(UnmovablePower), typeof(ShadowmeldPower),
        typeof(MultiplayerScalingModel)]; // The native scaling model changes enemy Block only.
    private static readonly HashSet<Type> SupportedEnd = [typeof(FuelTheFirePower), typeof(SedimentationPower),
        typeof(LifeSymphonyPendingPower), typeof(PlatingPower), typeof(Orichalcum),
        typeof(FakeOrichalcum), typeof(CloakClasp), typeof(RippleBasin), typeof(FrailPower),
        typeof(NoBlockPower), typeof(ShadowmeldPower), typeof(WeakPower), typeof(VulnerablePower),
        typeof(TemporaryStrengthPower), typeof(TemporaryDexterityPower), typeof(PaelsTears), typeof(ConstrictPower), typeof(IntangiblePower), typeof(Regret)];

    private static bool DealsTurnEndDamage(CardModel card) => card is Burn or Decay or Regret;

    private static readonly Dictionary<(Type Type, string Method), bool> OverrideCache = [];
    internal static bool Overrides(AbstractModel model, string name)
    {
        var key = (model.GetType(), name);
        if (!OverrideCache.TryGetValue(key, out bool value))
            OverrideCache[key] = value = key.Item1.GetMethods(BindingFlags.Instance | BindingFlags.Public).Any(m => m.Name == name
                && m.GetBaseDefinition().DeclaringType == typeof(AbstractModel) && m.DeclaringType != typeof(AbstractModel));
        return value;
    }

    internal static string? Uncertainty(LibrarianSession session, bool settlementDamage = false, bool possibleEnemyDeath = false)
    {
        var player = session.Player;
        var combat = player.Creature.CombatState!;
        foreach (var other in combat.Players)
        {
            if (other == player || other.Creature.IsDead || other.PlayerCombatState is not { } teammate) continue;
            // A teammate with no end-turn work cannot change this player's Block. Unknown
            // native/mod hooks on any participant are still inspected below.
            if (teammate.OrbQueue.Orbs.Any(orb => orb is not FrostOrb)
                || teammate.Hand.Cards.Any(card => card.HasTurnEndInHandEffect || card.Keywords.Contains(CardKeyword.Ethereal))
                || LibrarianBottomPlay041.MayAutoPlayAtEndTurn(other))
                return "multiplayer";
            if (LibrarianRuntime.TryGet(other, out var ally) && ally is not null &&
                (ally.ResolvingEndTurn || ally.Bindings.Count > 0 || ally.EndTasks.Count > 0 || ally.AfterHandCleanup.Count > 0
                 || ally.Orbs.HasDueExtraSettlement || ally.Orbs.Positions.Any(ally.Orbs.IsActivated)
                 || other.Relics.Any(r => !r.IsMelted && r is IOrbEndTurnListener)))
                return "multiplayer";
        }
        var hand = player.PlayerCombatState!.Hand.Cards;
        bool hasTurnEndDamage = hand.Any(DealsTurnEndDamage);
        bool exhausts = hand.Any(c => c.Keywords.Contains(CardKeyword.Ethereal));
        bool exhaustsBeforeHandEffects = exhausts && hand.Any(c => !c.HasTurnEndInHandEffect && c.Keywords.Contains(CardKeyword.Ethereal));
        if (hand.Any(c => c.HasTurnEndInHandEffect && !DealsTurnEndDamage(c) && c is not Doubt and not Shame)) return "hand";
        if (hasTurnEndDamage && hand.Any(c => DealsTurnEndDamage(c) && c.Enchantment is not null)) return "modifiers";
        bool takesDamage = settlementDamage || hasTurnEndDamage || player.Creature.GetPower<ConstrictPower>() is not null;
        foreach (var model in combat.IterateHookListeners())
        {
            var type = model.GetType();
            if (model is RelicModel { IsMelted: true }) continue;
            if (model is not LibrarianSpellVisualHooks040 && !PassiveModifiers.Contains(type)
                && BlockHooks.Any(n => Overrides(model, n)))
                return "modifiers";
            if (Overrides(model, "AfterAutoPostPlayPhaseEntered") && (model is not IAmInvincible invincible
                || invincible.Owner == player && player.PlayerCombatState.DrawPile.Cards.FirstOrDefault() == invincible)) return "bottom";
            if (takesDamage && model is not LibrarianSpellVisualHooks040 and not IntangiblePower and not ChargedStrikePower
                && DamageHooks.Any(n => Overrides(model, n))) return "modifiers";
            if (possibleEnemyDeath && DeathHooks.Any(n => Overrides(model, n))) return "combat";
            if (exhaustsBeforeHandEffects && model is not LibrarianCombatHooks && Overrides(model, "ShouldEtherealTrigger")
                || exhausts && model is not FeelNoPainPower and not LibrarianSpellVisualHooks040 && Overrides(model, "AfterCardExhausted")) return "hand";
            if (hand.Count > 0 && type.Assembly != typeof(AbstractModel).Assembly
                && (Overrides(model, "AfterCardChangedPiles") || Overrides(model, "AfterCardChangedPilesLate"))) return "hand";
            if (model is not LibrarianCombatHooks && !SupportedEnd.Contains(type) && EndHooks.Any(n => Overrides(model, n))) return "effects";
            if (player.PlayerCombatState.OrbQueue.Orbs.Count > 0 && type != typeof(GoldPlatedCables)
                && type != typeof(FocusPower) && OrbHooks.Any(n => Overrides(model, n)))
                return "effects";
        }
        if (player.PlayerCombatState.OrbQueue.Orbs.Any(o => o.GetType() != typeof(FrostOrb))) return "effects";
        return null;
    }

    internal static EndTurnBlockTotals Resolve(LibrarianSession session, EndTurnBlockProjection projection, Action resolveOrbs)
    {
        var player = session.Player;
        var creature = player.Creature;
        var models = creature.CombatState!.IterateHookListeners().ToArray();
        var total = new EndTurnBlockTotals(creature.Block);
        decimal multiplier = creature.GetPower<ShadowmeldPower>() is { } shadow ? (decimal)Math.Pow(2, shadow.Amount) : 1;
        void Gain(decimal amount) => total.Gain(Math.Max(0, amount * multiplier));
        int hp = creature.CurrentHp;
        void Damage(decimal amount, bool unblockable = false)
        {
            amount = Math.Max(0, amount);
            if (creature.GetPower<IntangiblePower>() is not null) amount = Math.Min(amount, 1);
            decimal blocked = unblockable ? 0 : Math.Min(amount, total.FinalBlock);
            total.Lose((int)blocked);
            hp -= (int)Math.Min(amount - blocked, hp);
            if (hp <= 0) throw new BlockPreviewUncertainException("combat");
        }
        projection.TidalBlockGained = amount => Gain(amount);
        projection.OrdinaryBlockGained = amount => Gain(amount);
        projection.BlockExpired = total.Lose;
        bool emptyAtVeryEarly = creature.Block == 0;
        // Native very-early snapshots precede all early gains, particularly Orichalcum vs Plating.
        foreach (var model in models)
            if (model is PlatingPower plating && plating.Owner == creature) Gain(plating.Amount);
        bool coreResolved = false;
        foreach (var model in models)
        {
            if (model is LibrarianCombatHooks)
            {
                resolveOrbs(); coreResolved = true;
            }
            if (model is not RelicModel relic || relic.IsMelted || relic.Owner != player) continue;
            if (relic is Orichalcum or FakeOrichalcum && emptyAtVeryEarly) Gain(relic.DynamicVars.Block.BaseValue);
            if (relic is CloakClasp) Gain((int)(player.PlayerCombatState!.Hand.Cards.Count * relic.DynamicVars.Block.BaseValue));
            if (relic is RippleBasin && !CombatManager.Instance.History.CardPlaysFinished.Any(e =>
                e.HappenedThisTurn(creature.CombatState) && LibrarianGameApi.PlayingPlayer(e.CardPlay) == player && e.CardPlay.Card.Type == CardType.Attack))
                Gain(relic.DynamicVars.Block.BaseValue);
        }
        if (!coreResolved) throw new InvalidOperationException("Native turn-end projection requires the registered Librarian hook.");
        var nativeOrbs = player.PlayerCombatState!.OrbQueue.Orbs;
        for (int i = 0; i < nativeOrbs.Count; i++)
        {
            int count = i == 0 && player.Relics.Any(r => r is GoldPlatedCables && !r.IsMelted) ? 2 : 1;
            for (int j = 0; j < count; j++) Gain(Math.Max(0, 2m + (creature.GetPower<FocusPower>()?.Amount ?? 0)));
        }
        var hand = player.PlayerCombatState.Hand.Cards;
        void Exhaust() => Gain(creature.GetPower<FeelNoPainPower>()?.Amount ?? 0);
        foreach (var card in hand)
            if (!card.HasTurnEndInHandEffect && card.Keywords.Contains(CardKeyword.Ethereal) && !LibrarianRuntime.IsEndTurnHandCard(card))
                Exhaust();
        // The native phase exhausts ordinary Ethereal cards first. Each status then resolves before its own Exhaust.
        foreach (var card in hand)
        {
            if (!card.HasTurnEndInHandEffect) continue;
            if (card is Burn or Decay)
                Damage(card.DynamicVars.Damage.BaseValue, card.DynamicVars.Damage.Props.HasFlag(ValueProp.Unblockable));
            if (card is Regret) Damage(hand.Count, unblockable: true);
            if (card.Keywords.Contains(CardKeyword.Ethereal)) Exhaust();
        }
        foreach (var model in models)
            if (model is ConstrictPower constrict && constrict.Owner == creature) Damage(constrict.Amount);
        return total;
    }
}

internal sealed class BlockPreviewUncertainException(string reason) : Exception
{
    internal string Reason { get; } = reason;
}
