using Librarian.Core;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Librarian.LibrarianCode.Powers.Implemented;

public sealed class OverlimitFormPower : ImplementedLibrarianPower
{
    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player || Owner.IsDead) return;
        var session = LibrarianRuntime.Get(player);
        bool triggered = false;
        foreach (var kind in session.Orbs.Select(OrbScope.Background))
            await Resolve(session.Orbs.Unlock(kind, Origin));

        await Resolve(session.Orbs.ActivateWithoutSwitch(session.Orbs.Foreground, OrbScope.Foreground, Origin));
        if (triggered)
        {
            Flash();
            LibrarianCardVisualRemaster.React(player, "OverlimitForm");
        }

        async Task Resolve(OrbOperationResult operation)
        {
            if (operation.Events.Count == 0) return;
            triggered = true;
            await LibrarianRuntime.Dispatch(session, choiceContext, operation);
            LibrarianCardVfx050.OverlimitOrbs(session, operation);
        }
    }
}
