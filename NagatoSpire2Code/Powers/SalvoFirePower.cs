using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SalvoFirePower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromCard<Shell>(), HoverTipFactory.FromPower<PlatingPower>()];

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner.Player || cardPlay.Card is not Shell || Owner.Player?.PlayerCombatState == null ||
			Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		Flash();
		await PowerCmd.Apply<TemporaryPlatingPower>(choiceContext, Owner, Amount, Owner, null);
	}
}
