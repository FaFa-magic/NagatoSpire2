using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FlagshipCommendationPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;

	internal static void Grant(Player player, CombatRoom room, int amount)
	{
		for (int i = 0; i < amount; i++)
			room.AddExtraReward(player, new CardUpgradeReward(player, flagshipCommendation: true));

		int pending = room.ExtraRewards[player].Count(reward => reward is CardUpgradeReward { IsFlagshipCommendation: true });
		var creature = player.Creature;
		if (creature.GetPower<FlagshipCommendationPower>() is { } power)
			power.SetAmount(pending);
		else
			ModelDb.Power<FlagshipCommendationPower>().ToMutable().ApplyInternal(creature, pending);
	}
}
