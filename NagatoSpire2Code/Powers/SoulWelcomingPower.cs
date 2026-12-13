using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SoulWelcomingPower : NagatoPowerModel
{
	private CardModel? _payload;

	protected override bool UsesPackedIcon => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromCard<Shell>(),
		.. HoverTipFactory.FromAffliction<Sealed>(),
		HoverTipFactory.FromKeyword(CardKeyword.Exhaust)
	];

	public override Task AfterApplied(Creature? applier, CardModel? cardSource) => RefreshShells(Owner);

	public override Task AfterRemoved(Creature oldOwner) => RefreshShells(oldOwner);

	private static Task RefreshShells(Creature owner)
	{
		if (owner.Player?.PlayerCombatState is { } state)
			foreach (var shell in state.AllCards.OfType<Shell>())
				shell.RefreshSeal();
		return Task.CompletedTask;
	}

	public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources,
		CardLocation cardLocation) =>
		isAutoPlay && card == _payload
			? new CardLocation(card.Owner, PileType.Exhaust, CardPilePosition.Bottom)
			: cardLocation;

	public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card != _payload || !cardPlay.IsAutoPlay || !cardPlay.IsLastInSeries ||
			CombatManager.Instance.IsOverOrEnding || Owner.IsDead ||
			_payload.Pile is not { IsCombatPile: true, Type: not PileType.Exhaust } pile)
			return;

		if (pile.Type != PileType.Play || cardPlay.ResultPile != PileType.Exhaust)
			await CardCmd.Exhaust(choiceContext, cardPlay.Card);
	}

	internal async Task PlayFromShell(PlayerChoiceContext choiceContext, CardModel card)
	{
		var previous = _payload;
		_payload = card;
		try
		{
			await CardCmd.AutoPlay(choiceContext, card, null, skipXCapture: true);
		}
		finally
		{
			_payload = previous;
		}
	}
}
