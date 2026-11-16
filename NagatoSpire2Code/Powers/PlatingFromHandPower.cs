using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class PlatingFromHandPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	public override PowerAssetProfile AssetProfile => new(
		IconPath: "res://images/atlases/power_atlas.sprites/block_next_turn_power.tres",
		BigIconPath: "res://images/powers/block_next_turn_power.png");
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override async Task BeforeSideTurnEndVeryEarly(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner) || Owner.IsDead || CombatManager.Instance.IsOverOrEnding ||
			Owner.Player is not { PlayerCombatState: { } state } player)
			return;
		int cards = state.Hand.Cards.Count;
		int repeats = Amount;
		Flash();
		await PowerCmd.Remove(this);
		for (int i = 0; i < repeats && cards > 0 && player.PlayerCombatState == state &&
			!Owner.IsDead && !CombatManager.Instance.IsOverOrEnding; i++)
			await PowerCmd.Apply<PlatingPower>(choiceContext, Owner, cards, Owner, null);
	}
}
