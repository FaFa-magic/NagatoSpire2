using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class MartialBearingPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<WindupPower>()];

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner.Player || player.PlayerCombatState == null || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		Flash();
		await PowerCmd.Apply<WindupPower>(choiceContext, Owner, Amount, Owner, null);
	}
}
