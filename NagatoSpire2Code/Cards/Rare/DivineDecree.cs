using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class DivineDecree() : NagatoCardModel(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		NagatoKeywords.Choice,
		CardKeyword.Exhaust
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<DivineDecreeWrathPower>(),
		HoverTipFactory.FromPower<DivineDecreeGuardPower>()
	];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. NagatoChoiceCmd.AssetPaths,
		.. ModelDb.Card<DivineDecreeWrath>().RunAssetPaths,
		.. ModelDb.Card<DivineDecreeGuard>().RunAssetPaths
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combatState || Owner.PlayerCombatState == null ||
			CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			return;

		CardModel[] options =
		[
			combatState.CreateCard<DivineDecreeWrath>(Owner),
			combatState.CreateCard<DivineDecreeGuard>(Owner)
		];

		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
