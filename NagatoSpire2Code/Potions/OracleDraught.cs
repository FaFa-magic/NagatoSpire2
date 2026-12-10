using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Potions;

public sealed class OracleDraught : NagatoPotionModel
{
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
	{
		AssertValidForTargetedPotion(target);
		if (target.Player is not { PlayerCombatState: { } state } player || state.DrawPile.IsEmpty)
			return;

		var card = (await CardSelectCmd.FromCombatPile(choiceContext, state.DrawPile, player,
			new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
		if (card != null && player.PlayerCombatState == state && card.Pile == state.DrawPile && target.IsAlive)
			await CardCmd.AutoPlay(choiceContext, card, null);
	}
}
