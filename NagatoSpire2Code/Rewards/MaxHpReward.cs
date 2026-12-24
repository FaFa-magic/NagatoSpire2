using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using STS2RitsuLib.Combat.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Rewards;

public sealed class MaxHpReward(Player player) : ModCustomReward(player)
{
	public const int Amount = 8;
	internal const string ImagePath = "res://images/packed/common_ui/top_bar/top_bar_heart.png";
	private static ModRewardDefinition? _definition;

	public static void Register() => _definition ??= ModRewardRegistry.For(MainFile.ModId)
		.RegisterOwned("MaxHp", (_, owner, _) => new MaxHpReward(owner));

	public override RewardType ModRewardType => _definition!.RewardType;
	protected override string DescriptionLocKey => "NAGATO_SPIRE2_REWARD_MAX_HP";
	protected override string RewardIconPath => ImagePath;

	public override LocString Description
	{
		get
		{
			var description = base.Description;
			description.Add("MaxHp", Amount);
			return description;
		}
	}

	protected override async Task<bool> OnSelect()
	{
		await CreatureCmd.GainMaxHp(Player.Creature, Amount);
		return true;
	}

	public override void MarkContentAsSeen() { }
}
