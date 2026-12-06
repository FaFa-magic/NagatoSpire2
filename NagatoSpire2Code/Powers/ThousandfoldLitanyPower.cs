using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ThousandfoldLitanyPower : NagatoPowerModel, INagatoChoiceListener
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(NagatoKeywords.Choice),
		NagatoHoverTips.Loading,
		HoverTipFactory.FromKeyword(NagatoKeywords.Ambush),
		HoverTipFactory.FromPower<PlatingPower>()
	];

	public Task AfterNagatoChoice(PlayerChoiceContext choiceContext) => GrantTemporaryPlating(choiceContext);

	internal Task AfterLoad(PlayerChoiceContext choiceContext) => GrantTemporaryPlating(choiceContext);

	internal Task AfterAmbush(PlayerChoiceContext choiceContext) => GrantTemporaryPlating(choiceContext);

	private async Task GrantTemporaryPlating(PlayerChoiceContext choiceContext)
	{
		if (Owner.Player?.PlayerCombatState == null
			|| Owner.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Amount <= 0)
			return;

		Flash();
		await PowerCmd.Apply<TemporaryPlatingPower>(choiceContext, Owner, Amount, Owner, null);
	}
}
