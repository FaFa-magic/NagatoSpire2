using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

[RegisterCard(typeof(NagatoCardPool), StableEntryStem = "ReturnToBloom")]
public sealed class SecondBloom() : NagatoCardModel(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	private static readonly ConditionalWeakTable<PlayerCombatState, CardPlayStartedEntry> LastTrigger = new();

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state
			|| (LastTrigger.TryGetValue(state, out var last) && last.HappenedThisTurn(combat)))
			return;

		var previous = CombatManager.Instance.History.CardPlaysStarted
			.TakeWhile(entry => entry.CardPlay != cardPlay)
			.LastOrDefault(entry => entry.CardPlay.Player == Owner && entry.HappenedThisTurn(combat));
		if (previous?.CardPlay.Card is not { } card)
			return;

		LastTrigger.AddOrUpdate(state, previous);
		if (card.Owner != Owner || card.HasBeenRemovedFromState || card.Pile is not { IsCombatPile: true, Type: not PileType.Play })
			card = card.CreateDupe(Owner);
		await CardCmd.AutoPlay(choiceContext, card, null);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
