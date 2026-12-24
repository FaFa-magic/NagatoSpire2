using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class FleetRegroup() : NagatoCardModel(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FleetRegroupPower>(1m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await PowerCmd.Apply<FleetRegroupPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["FleetRegroupPower"].BaseValue,
			Owner.Creature,
			this);

	protected override void OnUpgrade() => DynamicVars["FleetRegroupPower"].UpgradeValueBy(1m);
}
