using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;

namespace NagatoSpire2.NagatoSpire2Code.Potions;

public sealed class ArsenalFlask : NagatoPotionModel
{
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(CardKeyword.Ethereal),
		HoverTipFactory.FromCard<Warhead>(),
		HoverTipFactory.FromCard<ShellBody>(),
		HoverTipFactory.FromCard<ShellTail>()
	];

	protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
	{
		AssertValidForTargetedPotion(target);
		if (target.Player is not { } player || target.CombatState is not { } combat)
			return;

		CardModel[] parts =
		[
			combat.CreateCard<Warhead>(player),
			combat.CreateCard<ShellBody>(player),
			combat.CreateCard<ShellTail>(player)
		];
		foreach (var part in parts)
			part.AddKeyword(CardKeyword.Ethereal);

		await CardPileCmd.AddGeneratedCardsToCombat(parts, PileType.Hand, Owner);
	}
}
