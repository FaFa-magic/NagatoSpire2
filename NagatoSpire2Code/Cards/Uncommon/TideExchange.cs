using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class TideExchange() : NagatoCardModel(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice, CardKeyword.Exhaust];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(NagatoKeywords.Readiness),
		NagatoHoverTips.Loading
	];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. ModelDb.Card<TideExchangeReadiness>().RunAssetPaths,
		.. ModelDb.Card<TideExchangeReversal>().RunAssetPaths
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await NagatoChoiceCmd.Choose(choiceContext, Owner,
		[
			combat.CreateCard<TideExchangeReadiness>(Owner),
			combat.CreateCard<TideExchangeReversal>(Owner)
		]);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
