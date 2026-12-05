using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class PlatingOffering : NagatoChoiceOption
{
	public CardModel SourceCard { get; set; } = null!;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(3m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override async Task OnChosen(PlayerChoiceContext choiceContext) =>
		await PowerCmd.Apply<PlatingPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["PlatingPower"].BaseValue,
			Owner.Creature,
			SourceCard);

	protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(1m);
}
