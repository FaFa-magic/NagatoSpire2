using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class Afterglow() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CalculationBaseVar(0m),
		new CalculationExtraVar(1m),
		new CalculatedVar("CalculatedAmbush").WithMultiplier((card, _) =>
			card.Owner?.PlayerCombatState == null
				? 0
				: NagatoPlatingHistory.GetThisTurn(card.Owner))
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromKeyword(NagatoKeywords.Ambush)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await NagatoPlatingCmd.Trigger(choiceContext, Owner);
		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		var selected = await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1),
			card => card is NagatoAmbushCardModel,
			this);

		foreach (var card in selected.OfType<NagatoAmbushCardModel>())
		{
			if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
				break;
			if (card.Pile != state.Hand || card.Owner != Owner)
				continue;

			card.AmbushCount = (int)Math.Min(
				999999999L,
				card.AmbushCount + (long)NagatoPlatingHistory.GetThisTurn(Owner));
		}
	}

	protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
