using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class PlatingInvocation : NagatoChoiceOption
{
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		NagatoPlatingCmd.Trigger(choiceContext, Owner);
}
