using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class WindCycle() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Retain,
		CardKeyword.Exhaust
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<PlatingPower>(3m),
		new PowerVar<TemporaryPlatingPower>(3m)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromPower<VigorPower>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			return;

		if (IsUpgraded)
			await PowerCmd.Apply<PlatingPower>(
				choiceContext,
				Owner.Creature,
				DynamicVars["PlatingPower"].BaseValue,
				Owner.Creature,
				this);
		else
			await PowerCmd.Apply<TemporaryPlatingPower>(
				choiceContext,
				Owner.Creature,
				DynamicVars["TemporaryPlatingPower"].BaseValue,
				Owner.Creature,
				this);

		if (Owner.PlayerCombatState == state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
			await PowerCmd.Apply<VigorPower>(
				choiceContext,
				Owner.Creature,
				Owner.Creature.GetPowerAmount<PlatingPower>(),
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade()
	{
	}
}
