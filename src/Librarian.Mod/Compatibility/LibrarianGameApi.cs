global using Librarian.Compatibility;
using System.Runtime.CompilerServices;
using System.Threading;
using Godot;
using HarmonyLib;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Timeline;

namespace Librarian.Compatibility;

/// <summary>Fixed game API differences; both builds use the same gameplay and model identities.</summary>
internal static class LibrarianGameApi
{
#if LIBRARIAN_API_0107 && LIBRARIAN_API_0111
#error Select exactly one fixed Librarian game API target.
#elif !LIBRARIAN_API_0107 && !LIBRARIAN_API_0111
#error Define LIBRARIAN_API_0107 or LIBRARIAN_API_0111.
#endif

    internal static string GameVersion =>
#if LIBRARIAN_STORAGE
        MegaCrit.Sts2.Core.Modding.ModHelper.GetGameVersion() ?? "UNKNOWN";
#elif LIBRARIAN_API_0107
        MegaCrit.Sts2.Core.Debug.ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "UNKNOWN";
#else
        MegaCrit.Sts2.Core.Nodes.NGame.GetGameVersion();
#endif

    internal static IEnumerable<EpochModel> AllEpochs => EpochModel.AllEpochIds.Select(EpochModel.Get);

    internal static (int Wins, int Losses) CompletedRuns(CharacterStats? stats)
    {
        if (stats is null)
            return (0, 0);
#if LIBRARIAN_API_0115
        CharacterModeStats[] modes = [stats.StandardStats, stats.StandardStatsMultiplayer,
            stats.BlitzStats, stats.BlitzStatsMultiplayer, stats.DreadStats, stats.DreadStatsMultiplayer];
        return (modes.Sum(mode => mode.TotalWins), modes.Sum(mode => mode.TotalLosses));
#else
        return (stats.TotalWins, stats.TotalLosses);
#endif
    }

    internal static void SetStandardRunTotalsForAudit(CharacterStats stats, int wins, int losses)
    {
#if LIBRARIAN_API_0115
        stats.StandardStats.TotalWins = wins;
        stats.StandardStats.TotalLosses = losses;
#else
        stats.TotalWins = wins;
        stats.TotalLosses = losses;
#endif
    }

    internal static void BindModalHotkey(this NHotkeyManager hotkeys, string key, Node modal, Action pressed, Action released)
    {
#if LIBRARIAN_API_0114
        hotkeys.PushHotkeyPressedBinding(key, modal, pressed);
        hotkeys.PushHotkeyReleasedBinding(key, modal, released);
#else
        hotkeys.PushHotkeyPressedBinding(key, pressed);
        hotkeys.PushHotkeyReleasedBinding(key, released);
#endif
    }

    internal static void UnbindModalHotkey(this NHotkeyManager hotkeys, string key, Node modal, Action pressed, Action released)
    {
#if LIBRARIAN_API_0114
        hotkeys.RemoveHotkeyPressedBinding(key, modal, pressed);
        hotkeys.RemoveHotkeyReleasedBinding(key, modal, released);
#else
        hotkeys.RemoveHotkeyPressedBinding(key, pressed);
        hotkeys.RemoveHotkeyReleasedBinding(key, released);
#endif
    }

    internal static bool AreAchievementsAndEpochsLocked(IRunState run)
#if LIBRARIAN_API_0113
        => MegaCrit.Sts2.Core.Helpers.GameModeHelper.AreAchievementsAndEpochsLockedForRun(run);
#else
        => run.GameMode.AreAchievementsAndEpochsLocked();
#endif

    internal static bool IsCustomGame(IRunState run)
#if LIBRARIAN_API_0113
        => run.IsCustomGame;
#else
        => run.GameMode == GameMode.Custom;
#endif

    internal static bool IsStandardGame(SerializableRun run)
#if LIBRARIAN_API_0113
        => run.GameMode == GameMode.Standard && !run.IsCustomGame;
#else
        => run.GameMode == GameMode.Standard;
#endif

    internal static RunState CreatePracticeRun(Player player, IReadOnlyList<ActModel> acts, string seed)
#if LIBRARIAN_API_0113
        => RunState.CreateForNewRun([player], acts, [], GameMode.Standard, isCustom: true, 0, seed);
#else
        => RunState.CreateForNewRun([player], acts, [], GameMode.Custom, 0, seed);
#endif

    internal static LibrarianCombatHooks RegisteredCombatHooks =>
#if LIBRARIAN_API_0113
        ModelDb.RunModel<LibrarianCombatHooks>();
#else
        ModelDb.Singleton<LibrarianCombatHooks>();
#endif

    internal static bool IsUsingDirectionalNavigation(NControllerManager? controller)
#if LIBRARIAN_API_0107
        => controller?.IsUsingController == true;
#else
        => controller?.IsUsingDirectionalNavigation == true;
#endif

    internal static void ForceMouseMode(NControllerManager controller)
    {
#if LIBRARIAN_API_0107
        // The stable controller manager has no public mode setter. Its native
        // mouse handler releases focus, emits MouseDetected and refreshes glyphs.
        AccessTools.Method(typeof(NControllerManager), "CheckForMouseInput")
            .Invoke(controller, [new InputEventMouseButton { ButtonIndex = MouseButton.Left }]);
#else
        controller.ForceMouseMode();
#endif
    }

    internal static Task DrawAlly(PlayerChoiceContext parent, decimal count, Player ally, CardModel source)
    {
#if LIBRARIAN_API_0107
        var choice = new HookPlayerChoiceContext(ally, LocalContext.NetId!.Value, GameActionType.Combat);
        choice.PushModel(source);
#elif LIBRARIAN_API_0113
        var choice = new BranchingPlayerChoiceContext(source, LocalContext.NetId!.Value, parent);
#else
        var choice = new BranchingPlayerChoiceContext(source, LocalContext.NetId!.Value, GameActionType.Combat, parent);
#endif
        return choice.AssignTaskAndWaitForPauseOrCompletion(DrawAndPresent());

        async Task DrawAndPresent()
        {
            int drawn = (await CardPileCmd.Draw(choice, count, ally)).Count();
            if (drawn > 0)
                LibrarianCardVisualRemaster.PagesMoved(ally, source.Owner, source.GetType().Name, drawn);
        }
    }

    internal static async Task AutoPlay(PlayerChoiceContext context, Player player, CardModel card)
    {
#if LIBRARIAN_API_0107
        // A stable singleton hook has no owner. Only hook-origin plays need a
        // new native action; nested plays must keep their current action context.
        if (context is HookPlayerChoiceContext hook &&
            (hook.Source is LibrarianCombatHooks || !ReferenceEquals(hook.Owner, player)))
        {
            var owned = new HookPlayerChoiceContext(card, LocalContext.NetId!.Value,
                player.Creature.CombatState!, GameActionType.Combat);
            await owned.AssignTaskAndWaitForPauseOrCompletion(CardCmd.AutoPlay(owned, card, target: null));
            await owned.WaitForCompletion();
            return;
        }
#endif
        await CardCmd.AutoPlay(context, card, target: null);
    }

    internal static async Task<bool> ExhaustSucceeded(PlayerChoiceContext context, CardModel card)
    {
#if LIBRARIAN_API_0107
        var parent = ExhaustScope.Value;
        var observation = new ExhaustObservation(card);
        ExhaustScope.Value = observation;
        try { await CardCmd.Exhaust(context, card); return observation.Succeeded; }
        finally { ExhaustScope.Value = parent; }
#else
        return await CardCmd.Exhaust(context, card) is { success: true, targetPile: PileType.Exhaust };
#endif
    }

    internal static Player PlayingPlayer(CardPlay play)
#if LIBRARIAN_API_0107
        => PlayingPlayers.TryGetValue(play, out var snapshot) ? snapshot.Player : play.Card.Owner;
#else
        => play.Player;
#endif

    // Presentation uses the original command's actual targets and hit callbacks.
    // Keep a distinct name: the 0.111 instance FromCard would hide an extension.
    internal static AttackCommand FromLibrarianCard(this AttackCommand command, CardModel card, CardPlay play)
        => FromLibrarianCardWithPayment(command, card, play, 0);

    internal static AttackCommand FromLibrarianCardWithPayment(this AttackCommand command, CardModel card, CardPlay play, int paidFire)
    {
#if LIBRARIAN_API_0107
        command.FromCard(card);
#else
        command.FromCard(card, play);
#endif
        return LibrarianCardRemasterVfx.Attach(command, card, play, paidFire);
    }

#if LIBRARIAN_API_0107
    internal static AttackCommand FromCard(this AttackCommand command, CardModel card, CardPlay play)
        => command.FromCard(card);

    private sealed record PlayingPlayerSnapshot(Player Player);
    private static readonly ConditionalWeakTable<CardPlay, PlayingPlayerSnapshot> PlayingPlayers = new();

    // Capture before the first model hook can transfer ownership. Weak keys
    // follow the native CardPlay lifetime without retaining finished runs.
    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "BeforeCardPlayed")]
    private static class CapturePlayingPlayer
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardPlay cardPlay)
            => PlayingPlayers.GetValue(cardPlay, p => new PlayingPlayerSnapshot(p.Card.Owner));
    }

    private sealed class ExhaustObservation(CardModel card)
    {
        internal readonly CardModel Card = card;
        internal bool Succeeded;
        internal bool Captured;
    }
    private static readonly AsyncLocal<ExhaustObservation?> ExhaustScope = new();

    // Observe the native result before after-exhaust hooks can move the card again.
    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Add),
        [typeof(CardModel), typeof(PileType), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool)])]
    private static class ObserveExhaustMove
    {
        private static void Postfix(CardModel card, PileType newPileType, ref Task<CardPileAddResult> __result)
        {
            var scope = ExhaustScope.Value;
            if (scope is null || scope.Captured || newPileType != PileType.Exhaust || !ReferenceEquals(scope.Card, card)) return;
            scope.Captured = true;
            __result = Observe(__result, scope);
        }
        private static async Task<CardPileAddResult> Observe(Task<CardPileAddResult> task, ExhaustObservation scope)
        {
            var result = await task;
            scope.Succeeded = result.success;
            return result;
        }
    }
#endif
}
