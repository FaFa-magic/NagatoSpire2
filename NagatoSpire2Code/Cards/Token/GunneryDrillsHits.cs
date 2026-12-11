using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Common;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class GunneryDrillsHits() : NagatoChoiceOption(nameof(GunneryDrills))
{
	public CardModel SourceCard { get; set; } = null!;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Amount", 1)];

	public override Task OnChosen(PlayerChoiceContext choiceContext)
	{
		SourceCard.DynamicVars["Hits"].BaseValue = Math.Min(
			999999999m,
			SourceCard.DynamicVars["Hits"].BaseValue + DynamicVars["Amount"].BaseValue);

		return Task.CompletedTask;
	}
}
