using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class CedarPalisade() : NagatoCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Multiplier", 7)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
		HoverTipFactory.FromPower<PlatingPower>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		var card = (await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1),
			filter: null,
			source: this)).FirstOrDefault();

		if (Owner.PlayerCombatState != state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding ||
			card?.Owner != Owner ||
			card.Pile != state.Hand)
			return;

		int cost = card.EnergyCost.CostsX ? state.Energy : card.EnergyCost.GetWithModifiers(CostModifiers.All);
		var result = await CardCmd.Exhaust(choiceContext, card);

		if (result is { success: true } &&
			cost > 0 &&
			Owner.PlayerCombatState == state &&
			!Owner.Creature.IsDead &&
			!CombatManager.Instance.IsOverOrEnding)
			await PowerCmd.Apply<TemporaryPlatingPower>(
				choiceContext,
				Owner.Creature,
				cost * DynamicVars["Multiplier"].BaseValue,
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(3m);
}
