using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class RestrainingManeuver() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<StrengthPower>(4m),
		new PowerVar<WindupPower>(4m)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<WindupPower>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		var enemies = combat.GetOpponentsOf(Owner.Creature).Where(creature => creature.IsAlive).ToArray();
		await PowerCmd.Apply<StrengthPower>(
			choiceContext,
			enemies,
			-DynamicVars["StrengthPower"].BaseValue,
			Owner.Creature,
			this);

		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead && CombatState == combat)
			await PowerCmd.Apply<WindupPower>(
				choiceContext,
				enemies,
				DynamicVars["WindupPower"].BaseValue,
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["StrengthPower"].UpgradeValueBy(2m);
		DynamicVars["WindupPower"].UpgradeValueBy(2m);
	}
}
