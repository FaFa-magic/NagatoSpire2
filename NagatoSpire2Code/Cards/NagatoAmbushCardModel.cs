using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class NagatoAmbushCardModel : NagatoCardModel
{
	private readonly int _initialAmbushCount;

	protected NagatoAmbushCardModel(
		int energyCost,
		CardType type,
		CardRarity rarity,
		TargetType targetType,
		int initialAmbushCount = 0)
		: base(energyCost, type, rarity, targetType)
	{
		_initialAmbushCount = Math.Clamp(initialAmbushCount, 0, 999999999);
	}

	public int AmbushCount
	{
		get => DynamicVars["Ambush"].IntValue;
		set
		{
			AssertMutable();
			DynamicVars["Ambush"].BaseValue = Math.Clamp(value, 0, 999999999);
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Ambush];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Ambush", _initialAmbushCount)];

	protected sealed override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int count = AmbushCount;
		AmbushCount = 0;

		return OnPlayWithAmbush(choiceContext, cardPlay, count);
	}

	protected virtual async Task OnPlayWithAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay, int count)
	{
		var state = Owner.PlayerCombatState;
		await OnPlayBeforeAmbush(choiceContext, cardPlay);

		for (int i = 0; i < count; i++)
		{
			if (state == null
				|| Owner.PlayerCombatState != state
				|| Owner.Creature.IsDead
				|| CombatManager.Instance.IsOverOrEnding)
				break;

			await OnAmbush(choiceContext, cardPlay);
			await NotifyAmbushTriggered(choiceContext, state);
		}
	}

	protected async Task NotifyAmbushTriggered(PlayerChoiceContext choiceContext, PlayerCombatState state)
	{
		if (Owner.PlayerCombatState == state
			&& !Owner.Creature.IsDead
			&& !CombatManager.Instance.IsOverOrEnding
			&& Owner.Creature.GetPower<ThousandfoldLitanyPower>() is { } litany)
			await litany.AfterAmbush(choiceContext);
	}

	protected virtual Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		Task.CompletedTask;

	protected virtual Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

	public sealed override Task AfterCardDrawnEarly(
		PlayerChoiceContext choiceContext,
		CardModel card,
		bool fromHandDraw)
	{
		if (card == this
			&& Owner.PlayerCombatState != null
			&& !Owner.Creature.IsDead
			&& !CombatManager.Instance.IsOverOrEnding)
			AmbushCount++;

		return Task.CompletedTask;
	}
}
