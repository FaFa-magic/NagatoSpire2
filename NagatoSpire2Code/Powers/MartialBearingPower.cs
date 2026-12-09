using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class MartialBearingPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>(), HoverTipFactory.FromPower<WindupPower>()];

	internal async Task AfterPlatingTriggered(PlayerChoiceContext choiceContext)
	{
		Flash();
		await PowerCmd.Apply<WindupPower>(choiceContext, Owner, Amount, Owner, null);
	}
}
