using Librarian.Core;
using Librarian.LibrarianCode.Powers.Implemented;
using Librarian.LibrarianCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Librarian.Mechanics;

internal sealed record LibrarianBlockPreview(int? Minimum, int? Maximum, string? Uncertainty, long ExpiringBlock = 0,
    int CurrentBlock = 0, int? FinalMinimum = null, int? FinalMaximum = null, int CurrentWaves = 0)
{
    internal bool Exact => Minimum.HasValue && Minimum == Maximum;
    internal bool HasForecast => Maximum.HasValue;
    internal bool ShowIndicator => HasForecast ? Minimum != 0 || Maximum != 0 || ExpiringBlock > 0 : CurrentWaves > 0;
    internal string AmountText => !HasForecast ? LibrarianLanguage.Format("BLOCK_PREVIEW_WAVES", ("Amount", CurrentWaves))
        : Exact ? Signed(Minimum!.Value) : $"{Signed(Minimum!.Value)}–{Signed(Maximum!.Value)}";
    private static string Signed(int amount) => amount > 0 ? $"+{amount}" : amount < 0 ? $"−{-(long)amount}" : "+0";
    internal string TitleKey => HasForecast ? "LIBRARIAN_BLOCK_PREVIEW_TITLE" : "LIBRARIAN_BLOCK_PREVIEW_WAVE_TITLE";
    internal string Description
    {
        get
        {
            string reason = Uncertainty is null ? "" : "\n" + LibrarianLanguage.Format("BLOCK_PREVIEW_" + Uncertainty.ToUpperInvariant());
            if (!HasForecast)
                return LibrarianLanguage.Format("BLOCK_PREVIEW_BALANCE", ("Waves", CurrentWaves), ("Current", CurrentBlock)) + reason;
            string final = FinalMinimum == FinalMaximum ? FinalMinimum.ToString()! : $"{FinalMinimum}–{FinalMaximum}";
            return LibrarianLanguage.Format("BLOCK_PREVIEW_DESCRIPTION") + "\n" +
                LibrarianLanguage.Format("BLOCK_PREVIEW_TOTAL", ("Current", CurrentBlock), ("Change", AmountText), ("Final", final)) +
                (ExpiringBlock > 0 ? "\n" + LibrarianLanguage.Format("BLOCK_PREVIEW_EXPIRY", ("Amount", ExpiringBlock)) : "") + reason;
        }
    }
}

/// <summary>Project through the Core end-turn resolver; never call native commands, hooks or live RNG.</summary>
internal static class LibrarianEndTurnPreview
{
    internal static LibrarianBlockPreview Read(LibrarianSession session)
    {
        var player = session.Player;
        var creature = player.Creature;
        int currentBlock = creature.Block;
        int waves = session.Waves.Amount;
        LibrarianBlockPreview Unknown(string reason) => new(null, null, reason, CurrentBlock: currentBlock, CurrentWaves: waves);
        if (session.ResolvingEndTurn || session.Orbs.IsFaulted || session.Orbs.EndTurnResolved) return Unknown("resolving");
        if (creature.IsDead || CombatManager.Instance.IsOverOrEnding || creature.CombatState is not { } combat)
            return new(0, 0, null, CurrentBlock: currentBlock, FinalMinimum: currentBlock, FinalMaximum: currentBlock, CurrentWaves: waves);
        if (LibrarianBottomPlay041.MayAutoPlayAtEndTurn(player))
            return Unknown("bottom");
        if (session.Bindings.Count > 0) return Unknown("binding");
        if (session.AfterHandCleanup.Count > 0
            || session.EndTasks.Count != session.EndTaskPreviews.Count || session.EndTaskPreviews.Any(p => p is null))
            return Unknown("effects");
        var powers = creature.Powers.ToArray();
        var relics = player.Relics.Where(r => !r.IsMelted).ToArray();
        if (powers.OfType<IOrbEndTurnListener>().Any(p => p is not SedimentationPower and not LifeSymphonyPendingPower)
            || relics.OfType<IOrbEndTurnListener>().Any(r => r is not LibrarianRarePlaceholderOne and not LibrarianShopPlaceholder)
            || powers.OfType<IOrbAfterEndTurnListener>().Any(p => p is not ChargedStrikePower strike || strike.IsDue(session.Orbs.OwnerTurn))
            || relics.OfType<IOrbSettlementListener>().Any(r => r is not LibrarianUncommonPlaceholderOne and not LibrarianRarePlaceholderTwo)
            || relics.OfType<IOrbEventListener>().Any()
            || powers.OfType<IOrbEventListener>().Any(p => p is not LifelinePower and not EmberBookmarkPower and not WaterSpiritPower
                and not AncientCatalogPower and not ShiftingPagesPower and not TidalMarkPower and not PracticeMakesPerfectPower))
            return Unknown("effects");
        if (LibrarianNativeBlockPreview.Uncertainty(session) is { } uncertainty)
            return Unknown(uncertainty);
        var providers = powers.OfType<IOrbEndTurnRuleProvider>().ToArray();
        var rules = new EndTurnRules(OrbScope.All, providers.Any(p => p.PreserveActivation),
            !providers.Any(p => p.SettleAllActivated), providers.Any(p => p.PreserveBackgroundActivation));
        int branches = relics.OfType<LibrarianRarePlaceholderOne>().Any() ? 3 : 1;
        var results = new List<EndTurnBlockProjection>();
        var totals = new List<EndTurnBlockTotals>();
        try
        {
            for (int branch = 0; branch < branches; branch++)
            {
                // Native Plating pays out before the orb phase. Plating gained in that
                // phase replaces Waves but contributes no Block until a later turn.
                var copy = new EndTurnBlockProjection(session.Orbs, session.Waves,
                    creature.GetPower<EndlessTidePower>() is null && creature.GetPower<RidgeWardPower>() is null);
                copy.Waves.RetentionFloor = creature.GetPower<UnretreatingTidePower>()?.Amount ?? 0;
                copy.OnOperation = operation =>
                {
                    foreach (var change in operation.Events)
                        foreach (var listener in powers.OfType<IOrbEventListener>())
                        {
                            if (listener is LifelinePower lifeline && change.Kind == OrbEventKind.Imbued)
                                copy.Dispatch(copy.Orbs.Strengthen(copy.Orbs.Foreground, lifeline.Amount, OrbScope.All));
                            if (listener is EmberBookmarkPower bookmark && change.Kind == OrbEventKind.Extinguished && change.Orb == OrbKind.Fire)
                                copy.Dispatch(copy.Orbs.Gain(OrbKind.Fire, bookmark.Amount));
                            if (listener is ShiftingPagesPower pages && change.Kind == OrbEventKind.ForegroundChanged)
                                copy.OrdinaryBlockGained?.Invoke(pages.Amount);
                            if (listener is AncientCatalogPower catalog && session.OwnTurnOpen
                                && (change.Kind == OrbEventKind.Locked || change.Kind == OrbEventKind.Lost && change.ActualAmount > 0)
                                && copy.Orbs.TryMarkFirstThisTurn(catalog.Id.ToString()))
                                copy.OrdinaryBlockGained?.Invoke(catalog.Amount);
                        }
                };
                copy.AfterSettlement = request =>
                {
                    foreach (var listener in relics.OfType<IOrbSettlementListener>())
                        if (listener is LibrarianUncommonPlaceholderOne && request.Orb == OrbKind.Fire)
                            copy.Dispatch(copy.Orbs.Strengthen(OrbKind.Fire, 2, OrbScope.All));
                };
                int selectedBranch = branch;
                var total = LibrarianNativeBlockPreview.Resolve(session, copy, () => copy.Resolve(rules, projection =>
                {
                    foreach (var preview in session.EndTaskPreviews) preview!(projection);
                    foreach (var listener in powers.OfType<IOrbEndTurnListener>())
                    {
                        if (listener is SedimentationPower sedimentation)
                            foreach (var kind in copy.Orbs.Select(OrbScope.Background, ActivationFilter.Inactive).ToArray())
                                copy.Dispatch(copy.Orbs.Strengthen(kind, sedimentation.Amount, OrbScope.All));
                        if (listener is LifeSymphonyPendingPower symphony)
                            copy.Orbs.QueueExtraSettlement(OrbSelector.Named(OrbKind.Growth, OrbScope.All), symphony.Amount, "preview-symphony");
                    }
                    foreach (var listener in relics.OfType<IOrbEndTurnListener>())
                    {
                        if (listener is LibrarianRarePlaceholderOne)
                        {
                            var candidates = copy.Orbs.Snapshot().Orbs.Where(o => !o.IsLocked && !o.IsActivated).ToArray();
                            if (candidates.Length > 0) copy.Dispatch(copy.Orbs.Activate(candidates[selectedBranch % candidates.Length].Kind, OrbScope.All));
                        }
                        if (listener is LibrarianShopPlaceholder && copy.Orbs.Snapshot().Orbs.All(o => o.IsActivated))
                            copy.Orbs.SettleImmediatelyAsync(OrbSelector.Named(copy.Orbs.Foreground, OrbScope.All), 1,
                                copy.Settle, "preview-badge").GetAwaiter().GetResult();
                    }
                }, creature.GetPower<CooldownPower>() is not null).GetAwaiter().GetResult());
                long damage = copy.PotentialDamage + (relics.OfType<LibrarianRarePlaceholderTwo>().Any() ? 7L * copy.GrowthSettlements : 0);
                if (damage > 0)
                {
                    bool possibleDeath = combat.HittableEnemies.Any(e => (long)e.CurrentHp + e.Block <= damage);
                    if (LibrarianNativeBlockPreview.Uncertainty(session, settlementDamage: true, possibleEnemyDeath: possibleDeath) is { } damageUncertainty)
                        return Unknown(damageUncertainty);
                    // Fire and the Growth relic deal single-target damage. Combat can only end
                    // if their combined damage could defeat every living primary enemy.
                    if (combat.Enemies.Where(e => e.IsAlive && e.IsPrimaryEnemy)
                        .Sum(e => (long)e.CurrentHp + e.Block) <= damage)
                        return Unknown("combat");
                }
                results.Add(copy);
                totals.Add(total);
            }
            return new(totals.Min(p => p.NetChange), totals.Max(p => p.NetChange),
                totals.Select(p => p.NetChange).Distinct().Count() > 1 ? "random" : null, results[0].ExpiringBlock,
                currentBlock, totals.Min(p => p.FinalBlock), totals.Max(p => p.FinalBlock), waves);
        }
        catch (PreviewRandomRequiredException) { return Unknown("random"); }
        catch (BlockPreviewUncertainException e) { return Unknown(e.Reason); }
        catch (OverflowException) { return Unknown("effects"); }
    }

}
