using Librarian.Core;
using Librarian.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Librarian.LibrarianCode.Powers.Implemented;

public sealed class SpacetimeTwistPower : ImplementedLibrarianPower
{
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player || Owner.IsDead || !Owner.Powers.Contains(this)) return;
        var session = LibrarianRuntime.Get(player);
        if (!session.Orbs.TryMarkFirstThisTurn(Id.ToString())) return;
        var locked = session.Orbs.ResolveSelector(OrbSelector.Random(OrbScope.All), new LibrarianRuntime.GameOrbRandom(player))!.Value;
        var others = session.Orbs.Positions.Where(k => k != locked).ToArray();
        Flash();
        bool changed = false;
        await Resolve(session.Orbs.Lock(locked, 1, Origin));
        foreach (var kind in others)
        {
            await Resolve(session.Orbs.Strengthen(kind, Amount, OrbScope.All, Origin));
            await Resolve(session.Orbs.Activate(kind, OrbScope.All, Origin));
        }
        if (changed) LibrarianCardVisualRemaster.React(player, "SpacetimeTwist");
        async Task Resolve(OrbOperationResult result)
        {
            changed |= result.Events.Count > 0;
            await LibrarianRuntime.Dispatch(session, choiceContext, result);
        }
    }
}
