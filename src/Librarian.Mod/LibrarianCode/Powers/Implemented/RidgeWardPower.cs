using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Librarian.LibrarianCode.Powers.Implemented;

public sealed class RidgeWardPower : ImplementedLibrarianPower
{
    public override PowerStackType StackType => PowerStackType.Single;

    internal async Task ReplaceWaves(PlayerChoiceContext context, int amount, CardModel? cardSource)
    {
        int before = Owner.GetPower<PlatingPower>()?.Amount ?? 0;
        await PowerCmd.Apply<PlatingPower>(context, Owner, amount, Owner, cardSource);
        if ((Owner.GetPower<PlatingPower>()?.Amount ?? 0) > before)
            Flash();
    }
}
