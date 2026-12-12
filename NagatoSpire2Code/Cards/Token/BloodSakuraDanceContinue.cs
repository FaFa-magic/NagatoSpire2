using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class BloodSakuraDanceContinue() : NagatoChoiceOption(nameof(BloodSakuraDance))
{
	internal CardPlay SourcePlay { get; set; } = null!;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(1m)];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
			ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, SourcePlay.Card, SourcePlay);

	protected override void OnUpgrade() { }
}
