using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class ClimbMountNiitaka() : NagatoCardModel(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [.. HoverTipFactory.FromEnchantment<Instinct>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead ||
			Owner.PlayerCombatState is not { } state || CombatState is not { } combat)
			return;

		var instinct = ModelDb.Enchantment<Instinct>();
		for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
		{
			if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
				break;
			if (state.Hand.Cards.Count >= CardPile.MaxCardsInHand ||
				!Hook.ShouldDraw(combat, Owner, false, out _))
			{
				await CardPileCmd.Draw(choiceContext, 1m, Owner);
				break;
			}
			var attack = state.DrawPile.Cards.FirstOrDefault(card => card.Type == CardType.Attack);
			if (attack == null)
				break;
			if (state.DrawPile.Cards[0] != attack)
				await CardPileCmd.Add(attack, state.DrawPile, CardPilePosition.Top, skipVisuals: true);
			if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding ||
				state.DrawPile.Cards.FirstOrDefault() != attack)
				break;
			foreach (var card in await CardPileCmd.Draw(choiceContext, 1m, Owner))
				if (Owner.PlayerCombatState == state && !CombatManager.Instance.IsOverOrEnding &&
					card.Owner == Owner && !card.HasBeenRemovedFromState && instinct.CanEnchant(card))
					CardCmd.Enchant<Instinct>(card, 1m);
		}
	}

	protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
