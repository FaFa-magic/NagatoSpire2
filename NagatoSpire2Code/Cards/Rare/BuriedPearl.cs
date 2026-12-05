using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class BuriedPearl() : NagatoCardModel(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Replay", 2m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.Static(StaticHoverTip.ReplayStatic)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		var candidates = state.Hand.Cards
			.Where(card => !card.HasBeenRemovedFromState && card.GetEnchantedReplayCount() == 0)
			.ToArray();

		if (candidates.Length == 0)
			return;

		var preferred = candidates
			.Where(card => !card.Keywords.Contains(CardKeyword.Unplayable))
			.ToArray();

		var selected = Owner.RunState.Rng.CombatCardSelection.NextItem(
			preferred.Length > 0 ? preferred : candidates);
		if (selected != null)
		{
			selected.BaseReplayCount += DynamicVars["Replay"].IntValue;
			await CardPileCmd.Add(selected, state.DrawPile, CardPilePosition.Random);
		}
	}

	protected override void OnUpgrade() => DynamicVars["Replay"].UpgradeValueBy(1m);
}
