using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Combat;
using Librarian.Core;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Librarian.LibrarianCode.Powers.Implemented;

/// <summary>One stack per live cast. Each scheduled callback owns its own lifetime.</summary>
public sealed class CropRotationPower : ImplementedLibrarianPower
{
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
        => ResolveAtHandDraw(player, context);

    public void Schedule(LibrarianSession session, int remaining)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(remaining);
        async Task Tick(PlayerChoiceContext context)
        {
            // Removed/replaced powers must not leave invisible scheduled effects behind.
            if (!Owner.Powers.Contains(this) || Owner.IsDead) return;
            var candidates = session.Orbs.Positions.Where(k => !session.Orbs.IsLocked(k) && !session.Orbs.IsActivated(k)).ToArray();
            Flash();
            if (candidates.Length > 0)
            {
                var chosen = candidates[new LibrarianRuntime.GameOrbRandom(session.Player).NextInt(candidates.Length)];
                await LibrarianRuntime.Dispatch(session, context, session.Orbs.Activate(chosen, OrbScope.All, Origin));
            }
            // Like native LightningRodPower, even an empty candidate set consumes duration.
            if (!Owner.Powers.Contains(this) || Owner.IsDead) return;
            if (--remaining == 0) await PowerCmd.Decrement(this);
            else session.QueueNextTurn(this, Tick);
        }
        session.QueueNextTurn(this, Tick);
    }
}
