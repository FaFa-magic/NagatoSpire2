using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class LanternInsight : NagatoChoiceOption
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

	public override async Task OnChosen(PlayerChoiceContext choiceContext) =>
		await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
}
