using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class TideExchangePower : NagatoPowerModel, ITemporaryPower
{
	private sealed class Data
	{
		public readonly Dictionary<CardPlay, int> Plays = [];
	}

	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	public AbstractModel OriginModel => ModelDb.Card<TideExchange>();
	public PowerModel InternallyAppliedPower => ModelDb.Power<TideExchangePower>();

	protected override object InitInternalData() => new Data();

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (Owner.Player is { PlayerCombatState.Phase: not (PlayerTurnPhase.None or PlayerTurnPhase.End) } player &&
			cardPlay.Player == player)
			GetInternalData<Data>().Plays[cardPlay] = Amount;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!GetInternalData<Data>().Plays.Remove(cardPlay, out int stacks) ||
			Owner.Player is not { PlayerCombatState: { } state } player)
			return;

		bool CanResolve() => player.PlayerCombatState == state && !Owner.IsDead &&
			!CombatManager.Instance.IsOverOrEnding && state.Phase is not (PlayerTurnPhase.None or PlayerTurnPhase.End);

		for (int i = 0; i < stacks && CanResolve(); i++)
		{
			Flash();
			await CardPileCmd.Draw(choiceContext, 1m, player);
			if (!CanResolve())
				return;
			if (state.Hand.Cards.Count == 0)
				continue;
			var card = (await CardSelectCmd.FromHand(choiceContext, player,
				new CardSelectorPrefs(SelectionScreenPrompt, 1), filter: null, source: this)).FirstOrDefault();
			if (CanResolve() && card?.Owner == player && card.Pile == state.Hand && !card.HasBeenRemovedFromState)
				await CardPileCmd.Add(card, state.DrawPile, CardPilePosition.Random);
		}
	}

	public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (participants.Contains(Owner))
			await PowerCmd.Remove(this);
	}
}
