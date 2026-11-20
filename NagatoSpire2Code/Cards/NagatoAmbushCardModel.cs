using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class NagatoAmbushCardModel(int energyCost, CardType type, CardRarity rarity, TargetType targetType)
	: NagatoCardModel(energyCost, type, rarity, targetType)
{
	private int _ambushCount;

	[SavedProperty]
	public int AmbushCount
	{
		get => _ambushCount;
		set
		{
			AssertMutable();
			_ambushCount = Math.Clamp(value, 0, 999999999);
			DynamicVars["Ambush"].BaseValue = _ambushCount;
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Ambush];
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Ambush", AmbushCount)];

	public sealed override Task AfterCardDrawnEarly(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card == this && Owner.PlayerCombatState != null && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
			AmbushCount += 1 + Math.Max(0, Owner.Creature.GetPower<ClimbMountNiitakaPower>()?.Amount ?? 0);
		return Task.CompletedTask;
	}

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
			if (state == null || Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
				break;
			await OnAmbush(choiceContext, cardPlay);
		}
	}

	protected virtual Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
	protected virtual Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
}
