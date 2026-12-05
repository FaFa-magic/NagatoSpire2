using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class StaggeredCover() : NagatoCardModel(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override bool GainsBlock => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12m, ValueProp.Move)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state)
			return;

		bool CanResolve() =>
			Owner.PlayerCombatState == state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding;

		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
		var discard = state.DiscardPile;
		if (!CanResolve() || discard.Cards.Count == 0)
			return;

		var first = (await CardSelectCmd.FromCombatPile(
			choiceContext,
			discard,
			Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
		if (!CanResolve() || first == null || first.Pile != discard)
			return;

		CardModel? second = discard.Cards.Count > 1
			? (await CardSelectCmd.FromCombatPile(
				choiceContext,
				discard,
				Owner,
				new CardSelectorPrefs(new LocString("cards", Id.Entry + ".secondSelectionScreenPrompt"), 1),
				card => card != first)).FirstOrDefault()
			: null;

		if (CanResolve())
			await CardPileCmd.Add(
				new[] { second, first }.OfType<CardModel>().Where(card => card.Pile == discard).ToArray(),
				state.DrawPile,
				CardPilePosition.Top);
	}

	protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
