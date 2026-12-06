using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class CourtOffering() : NagatoCardModel(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Ethereal,
		NagatoKeywords.Readiness
	];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card == this
			|| card.EnergyCost.CostsX
			|| card.EnergyCost.Canonical < 0
			|| Owner?.PlayerCombatState is not { } state
			|| Pile != state.Hand
			|| card.Owner != Owner
			|| card.Pile != state.Hand)
			return false;

		var hand = state.Hand.Cards;
		int selfIndex = -1;
		int targetIndex = -1;
		for (int i = 0; i < hand.Count; i++)
		{
			if (hand[i] == this)
				selfIndex = i;
			else if (hand[i] == card)
				targetIndex = i;
		}

		if (selfIndex < 0 || targetIndex < 0)
			return false;

		decimal delta = DynamicVars.Energy.BaseValue;
		modifiedCost = targetIndex < selfIndex
			? originalCost - delta
			: originalCost + delta;
		return true;
	}

	public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (Owner?.PlayerCombatState is { } state
			&& (card == this || card.Owner == Owner)
			&& (Pile == state.Hand || oldPileType == PileType.Hand || card.Pile == state.Hand))
			foreach (var handCard in state.Hand.Cards)
				handCard.InvokeEnergyCostChanged();

		return Task.CompletedTask;
	}

	protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Ethereal);
}
