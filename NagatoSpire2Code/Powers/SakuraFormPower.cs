using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using NagatoSpire2.NagatoSpire2Code.Afflictions;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SakuraFormPower : NagatoPowerModel
{
	protected override bool UsesPackedIcon => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task BeforeSideTurnEnd(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| !participants.Contains(Owner)
			|| Owner.Player is not { PlayerCombatState: { } state } player
			|| Owner.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Amount <= 0)
			return;

		int repeats = Amount;
		for (int i = 0; i < repeats; i++)
		{
			if (Owner.IsDead
				|| CombatManager.Instance.IsOverOrEnding
				|| player.PlayerCombatState != state
				|| !Owner.Powers.Contains(this))
				break;

			CardPile drawPile = state.DrawPile;
			if (drawPile.Cards.Count == 0)
				break;

			Flash();
			var selected = (await CardSelectCmd.FromCombatPile(
				choiceContext,
				drawPile,
				player,
				new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();

			if (selected == null
				|| selected.HasBeenRemovedFromState
				|| selected.Owner != player
				|| selected.Pile != drawPile
				|| Owner.IsDead
				|| CombatManager.Instance.IsOverOrEnding
				|| player.PlayerCombatState != state)
				continue;

			if (selected.Affliction is Sealed seal)
				await seal.Play(choiceContext);
			else
				await CardCmd.AutoPlay(choiceContext, selected, null);
		}
	}
}
