using Librarian.Core;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Librarian.LibrarianCode.Powers.Implemented;

/// <summary>Ordinary and upgraded notes occupy distinct power instances with the same saved model ID.</summary>
public sealed class OverfishingPower : ImplementedLibrarianPower
{
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", 0m)];
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public bool GeneratesUpgradedNotes => UpgradedNotes > 0;
    public override LocString Title => GeneratesUpgradedNotes ? new("powers", Id.Entry + ".upgradedTitle") : base.Title;
    public override LocString Description => GeneratesUpgradedNotes ? new("powers", Id.Entry + ".upgradedDescription") : base.Description;
    protected override string SmartDescriptionLocKey => GeneratesUpgradedNotes
        ? Id.Entry + ".upgradedSmartDescription" : base.SmartDescriptionLocKey;
    public void RegisterTurns(int turns)
    {
        AssertMutable();
        if (turns < 0) throw new ArgumentOutOfRangeException(nameof(turns));
        DynamicVars["Remaining"].BaseValue = checked(DynamicVars["Remaining"].IntValue + turns);
        InvokeDisplayAmountChanged();
    }
    public bool TryConsumeTurn()
    {
        AssertMutable();
        if (DynamicVars["Remaining"].IntValue <= 0) return false;
        DynamicVars["Remaining"].BaseValue -= 1;
        InvokeDisplayAmountChanged();
        return true;
    }
    [MegaCrit.Sts2.Core.Saves.Runs.SavedProperty] public int NormalNotes { get; set; }
    [MegaCrit.Sts2.Core.Saves.Runs.SavedProperty] public int UpgradedNotes { get; set; }
    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        // The correct title must already be available when the native power node is created.
        if (cardSource?.IsUpgraded == true) UpgradedNotes = (int)amount;
        else NormalNotes = (int)amount;
        return base.BeforeApplied(target, amount, applier, cardSource);
    }
    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power == this)
        {
            if (GeneratesUpgradedNotes) UpgradedNotes = Amount;
            else NormalNotes = Amount;
        }
        return Task.CompletedTask;
    }
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner.Player || Owner.IsDead) return;
        // Preserve the original hand-limit order even if the upgraded copy was played first.
        var stacks = Owner.Powers.OfType<OverfishingPower>().ToArray();
        if (stacks.FirstOrDefault() != this) return;
        int ordinary = stacks.Sum(stack => stack.NormalNotes);
        int total = ordinary + stacks.Sum(stack => stack.UpgradedNotes);
        for (int i = 0; i < total; i++)
        {
            var note = combatState.CreateCard<Librarian.LibrarianCode.Cards.StudyNotes>(player);
            if (i >= ordinary) { note.UpgradeInternal(); note.FinalizeUpgradeInternal(); }
            CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardToCombat(note, PileType.Hand, player), 1.2f);
        }
    }
}
