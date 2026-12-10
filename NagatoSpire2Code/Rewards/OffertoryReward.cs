using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using STS2RitsuLib.Combat.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Rewards;

public sealed class OffertoryReward(Player player, bool upgraded) : SpecialCardReward(CreateCard(player, upgraded), player)
{
	internal const string ImagePath = "res://NagatoSpire2/images/rewards/OffertoryReward.png";
	private static ModRewardDefinition _normal = null!;
	private static ModRewardDefinition _upgraded = null!;

	public static void Register()
	{
		var registry = ModRewardRegistry.For(MainFile.ModId);
		_normal ??= registry.RegisterOwned("Offertory", (_, owner, _) => new OffertoryReward(owner, false));
		_upgraded ??= registry.RegisterOwned("OffertoryPlus", (_, owner, _) => new OffertoryReward(owner, true));
	}

	protected override RewardType RewardType => (upgraded ? _upgraded : _normal).RewardType;
	protected override string IconPath => ImagePath;
	public override SerializableReward ToSerializable() => new() { RewardType = RewardType };

	private static Offertory CreateCard(Player player, bool upgraded)
	{
		var card = player.RunState.CreateCard<Offertory>(player);
		if (upgraded)
		{
			card.UpgradeInternal();
			card.FinalizeUpgradeInternal();
		}
		return card;
	}
}
