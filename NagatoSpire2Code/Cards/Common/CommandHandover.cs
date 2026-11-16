using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class CommandHandover() : NagatoCardModel(3, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var card = state.Hand.Cards.Where(card => card.Type == CardType.Power && !card.EnergyCost.CostsX &&
				!card.Keywords.Contains(CardKeyword.Unplayable))
			.MaxBy(card => card.EnergyCost.GetWithModifiers(CostModifiers.All));
		if (card == null || card.EnergyCost.GetWithModifiers(CostModifiers.All) <= 0)
			return;
		card.EnergyCost.SetThisTurn(0, reduceOnly: true);
		card.InvokeEnergyCostChanged();
	}

	protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
