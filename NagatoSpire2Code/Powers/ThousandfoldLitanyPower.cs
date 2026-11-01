using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ThousandfoldLitanyPower : NagatoPowerModel, INagatoChoiceListener
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public async Task AfterNagatoChoice(PlayerChoiceContext choiceContext)
	{
		if (Owner.Player?.PlayerCombatState is not { } state || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		int amount = Amount;
		Flash();
		await PowerCmd.Apply<TemporaryPlatingPower>(choiceContext, Owner, amount, Owner, null);
		if (Owner.Player.PlayerCombatState == state && !Owner.IsDead && !CombatManager.Instance.IsOverOrEnding &&
			Owner.Powers.Contains(this) && Amount < int.MaxValue)
			await PowerCmd.ModifyAmount(choiceContext, this, 1m, Owner, null, true);
	}
}
