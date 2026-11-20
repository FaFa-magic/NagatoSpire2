using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SoulWelcomingPower : NagatoPowerModel
{
	protected override bool UsesPackedIcon => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Loading, HoverTipFactory.FromPower<WindupPower>()];

	internal async Task AfterLoad(PlayerChoiceContext choiceContext)
	{
		Flash();
		await PowerCmd.Apply<WindupPower>(choiceContext, Owner, Amount, Owner, null);
	}
}
