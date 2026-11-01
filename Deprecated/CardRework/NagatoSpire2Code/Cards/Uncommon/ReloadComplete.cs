using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class ReloadComplete() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Loading, HoverTipFactory.FromCard<Shell>()];
	protected override IEnumerable<string> ExtraRunAssetPaths => [.. base.ExtraRunAssetPaths, .. ModelDb.Card<Shell>().RunAssetPaths];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || CombatState is not { } combat ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		int count = NagatoLoadingPile.GetRemainingCapacity(Owner);
		for (int i = 0; i < count; i++)
		{
			if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.PlayerCombatState != state ||
				NagatoLoadingPile.GetRemainingCapacity(Owner) == 0)
				break;
			var shell = combat.CreateCard<Shell>(Owner);
			await NagatoLoadingPile.Load(choiceContext, shell, generated: true);
		}
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
