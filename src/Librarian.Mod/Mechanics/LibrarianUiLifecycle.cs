using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using STS2RitsuLib;
using STS2RitsuLib.Ui.Shell;

namespace Librarian.Mechanics;

internal static class LibrarianUiLifecycle
{
    // One subscription per game process. A menu instance is replaced on every return.
    private static IDisposable? _menus;
    private static IDisposable? _combat;

    internal static void Initialize()
    {
        _menus ??= RitsuLibFramework.SubscribeLifecycle<MainMenuReadyEvent>(_ =>
        {
            if (NGame.Instance?.MainMenu is not { } menu || !GodotObject.IsInstanceValid(menu)
                || !menu.IsInsideTree() || menu.IsQueuedForDeletion()) return;
            LibrarianArchitectReview102.Schedule(menu);
            LibrarianUpdateNotice051.Schedule(menu);
        }, replayCurrentState: false);
        _combat ??= RitsuLibFramework.SubscribeLifecycle<CombatEndedEvent>(_ =>
            LibrarianBindingVfx.PruneDetached(), replayCurrentState: false);
    }

    internal static bool CanPresent(NMainMenu menu) =>
        menu.IsVisibleInTree() && !menu.SubmenuStack.SubmenusOpen
        && ActiveScreenContext.Instance?.IsCurrent(menu) == true
        && NModalContainer.Instance is { OpenModal: null }
        && !RitsuBlockingOverlayRegistry.HasActiveBlockingOverlay(menu.GetViewport());
}
