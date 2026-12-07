using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class EightfoldKagura() : NagatoCardModel(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(2m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		NagatoHoverTips.Loading,
		HoverTipFactory.FromPower<PlatingPower>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		int loaded = 0;
		foreach (var card in state.Hand.Cards.ToArray())
		{
			if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
				break;

			if (card == this || card.Pile != state.Hand || card.HasBeenRemovedFromState)
				continue;

			await NagatoLoadingPile.Load(choiceContext, card);
			if (card.Pile != state.Hand)
				loaded++;
		}

		if (loaded > 0 && Owner.PlayerCombatState == state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
			await PowerCmd.Apply<PlatingPower>(
				choiceContext,
				Owner.Creature,
				DynamicVars["PlatingPower"].BaseValue * loaded,
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
