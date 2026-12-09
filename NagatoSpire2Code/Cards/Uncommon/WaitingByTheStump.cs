using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

[RegisterCard(typeof(NagatoCardPool), StableEntryStem = "ImmovableAsMountain")]
public sealed class WaitingByTheStump() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(4m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card != this || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await PowerCmd.Apply<PlatingPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["PlatingPower"].BaseValue,
			Owner.Creature,
			this);
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target != Owner.Creature
			|| result.UnblockedDamage <= 0
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| HasBeenRemovedFromState
			|| Pile is not { Type: not PileType.Exhaust and not PileType.Play })
			return;

		await CardCmd.Exhaust(choiceContext, this);
	}

	protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(2m);
}
