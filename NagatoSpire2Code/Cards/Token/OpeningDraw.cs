using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class OpeningDraw() : NagatoChoiceOption(nameof(PiercingOnslaught))
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
}
