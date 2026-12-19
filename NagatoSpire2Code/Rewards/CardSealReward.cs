using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Rewards;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using STS2RitsuLib.Combat.Rewards;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Rewards;

public sealed class CardSealReward(Player player) : ModCustomReward(player)
{
	internal const string ImagePath = "res://NagatoSpire2/images/rewards/NagatosEdictReward.png";
	private static ModRewardDefinition? _definition;

	public static void Register() => _definition ??= ModRewardRegistry.For(MainFile.ModId)
		.RegisterOwned("CardSeal", (_, owner, _) => new CardSealReward(owner));

	public override RewardType ModRewardType => _definition!.RewardType;
	protected override string DescriptionLocKey => "NAGATO_SPIRE2_REWARD_CARD_SEAL";
	protected override string RewardIconPath => ImagePath;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => NagatoHoverTips.NagatosEdict;

	private static bool CanSeal(CardModel card) =>
		card.Affliction == null && ModelDb.Affliction<Sealed>().CanAfflict(card);

	private static bool CanEnchant(CardModel card) =>
		card.Enchantment == null && ModelDb.Enchantment<Swift>().CanEnchant(card);

	private static bool CanSelect(CardModel card) => CanSeal(card) || CanEnchant(card);

	protected override async Task<bool> OnSelect()
	{
		if (!Player.Deck.Cards.Any(CanSelect))
			return true;
		var cards = (await CardSelectCmd.FromDeckGeneric(Player,
			new CardSelectorPrefs(new LocString("gameplay_ui", "NAGATO_SPIRE2_REWARD_CARD_SEAL.selectionScreenPrompt"), 1)
			{
				RequireManualConfirmation = true
			}, CanSelect)).ToArray();
		foreach (var card in cards)
		{
			if (card.Owner != Player || card.Pile != Player.Deck)
				continue;
			if (CanSeal(card))
				card.GetOrCreateCapability<PermanentSealedCapability>();
			if (CanEnchant(card))
				CardCmd.Enchant<Swift>(card, 1m);
		}
		return cards.Length > 0;
	}

	public override void MarkContentAsSeen() { }
}
