using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Nodes;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SakuraFormPower : NagatoPowerModel
{
	private CardModel? _doubledCard;

	protected override bool UsesPackedIcon => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		SakuraFormBackground.SetActive(true);
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		if (oldOwner.CombatState?.Players.Any(player =>
			player.Creature.IsAlive && player.Creature.GetPowerAmount<SakuraFormPower>() > 0) != true)
			SakuraFormBackground.SetActive(false);
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		SakuraFormBackground.SetActive(false);
		return Task.CompletedTask;
	}

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
		card == _doubledCard ? playCount + 1 : playCount;

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		if (card == _doubledCard)
			_doubledCard = null;
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnEndLate(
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

		int triggered = 0;
		while (triggered < Amount)
		{
			triggered++;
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

			_doubledCard = selected;
			try
			{
				if (selected.Affliction is Sealed seal)
					await seal.Play(choiceContext);
				else
					await CardCmd.AutoPlay(choiceContext, selected, null);
			}
			finally
			{
				if (_doubledCard == selected)
					_doubledCard = null;
			}
		}
	}

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_doubledCard = null;
	}
}
