using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

[RegisterCard(typeof(NagatoCardPool), StableEntryStem = "CourtOffering")]
public sealed class BothShores() : NagatoCardModel(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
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
		for (int i = 0; i < hand.Count; i++)
		{
			if (hand[i] != this)
				continue;

			if (i > 0 && hand[i - 1] == card)
				modifiedCost -= DynamicVars.Energy.BaseValue;
			else if (i + 1 < hand.Count && hand[i + 1] == card)
				modifiedCost += DynamicVars.Energy.BaseValue;
			return modifiedCost != originalCost;
		}
		return false;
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

	protected override void OnUpgrade() => AddKeyword(NagatoKeywords.Readiness);
}
