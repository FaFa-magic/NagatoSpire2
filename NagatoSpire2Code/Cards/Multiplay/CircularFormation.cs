using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;

public sealed class CircularFormation()
	: NagatoCardModel(2, CardType.Power, CardRarity.Uncommon, TargetType.AllAllies)
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(5m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		var players = combat.Players
			.Select(player => player.Creature)
			.Where(creature => creature.IsAlive)
			.ToArray();

		await PowerCmd.Apply<PlatingPower>(
			choiceContext,
			players,
			DynamicVars["PlatingPower"].BaseValue,
			Owner.Creature,
			this);

		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead && CombatState == combat)
			await PowerCmd.Apply<CircularFormationPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
	}

	protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(2m);
}
