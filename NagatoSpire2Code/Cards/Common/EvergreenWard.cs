using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class EvergreenWard() : NagatoCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Loading];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state ||
			CombatManager.Instance.IsOverOrEnding ||
			Owner.Creature.IsDead)
			return;

		var selected = (await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1),
			filter: NagatoLoadingPile.CanLoad,
			source: this)).FirstOrDefault();

		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
			return;

		if (selected?.Owner == Owner && selected.Pile == state.Hand)
			await NagatoLoadingPile.Load(choiceContext, selected);

		if (Owner.PlayerCombatState == state)
			await NagatoLoadingPile.Pack(choiceContext, Owner);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
