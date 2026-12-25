using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Librarian.LibrarianCode.Powers.Implemented;

public sealed class FuelTheFirePower : ImplementedLibrarianPower
{
    public void SnapshotEndTurnLayers()
    {
        if (LibrarianRuntime.For(Owner) is { } session)
            session.EndTurnBottomSnapshot = LibrarianBottomPlay041.CaptureEndTurnSnapshot(session.Player, Amount);
    }

    public override Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
        => ResolveAtTurnEnd(context, side, participants, PlayLayers);

    private async Task PlayLayers(LibrarianSession session, PlayerChoiceContext context)
    {
        if (session.EndTurnBottomSnapshot is not { FuelLayers: > 0 } snapshot) return;
        session.EndTurnBottomSnapshot = null;
        Flash();
        await LibrarianBottomPlay041.ResolveEndTurnBottomStageAsync(context, session.Player, snapshot);
    }
}
