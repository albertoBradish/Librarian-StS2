using Librarian.Core;
using Librarian.Mechanics;
using Librarian.LibrarianCode.Powers.Implemented;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Librarian.LibrarianCode.Cards.PowerCards;

public sealed class RidgeWard() : ImplementedPowerCard(2, CardRarity.Ancient)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Tide", 6m), new PowerVar<RidgeWardPower>(1m)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [LibrarianLanguage.NativeTip(() => HoverTipFactory.FromPower<PlatingPower>())];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await LibrarianRuntime.Dispatch(Session, choiceContext,
            Session.Orbs.Gain(OrbKind.Tide, DynamicVars["Tide"].IntValue, new(Id.ToString())));
        await Apply<RidgeWardPower>(choiceContext, DynamicVars["RidgeWardPower"].BaseValue);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
