using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class CircularFormationPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Single;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.IsDead ||
			CombatManager.Instance.IsOverOrEnding || Owner.CombatState is not { } combat)
			return Task.CompletedTask;
		var players = combat.Players.Select(player => player.Creature).Where(creature => creature.IsAlive).ToArray();
		if (players.Length == 0)
			return Task.CompletedTask;
		int block = (int)Math.Ceiling(players.Sum(creature => (decimal)creature.Block) / players.Length);
		Flash();
		foreach (var player in players)
		{
			if (player.Block > block)
				player.LoseBlockInternal(player.Block - block);
			else
				player.GainBlockInternal(block - player.Block);
		}
		return Task.CompletedTask;
	}
}
