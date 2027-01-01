using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class OffertoryPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Single;
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Upgraded", 0)];

	[SavedProperty]
	public bool IsUpgradedReward
	{
		get => DynamicVars["Upgraded"].IntValue > 0;
		set
		{
			AssertMutable();
			DynamicVars["Upgraded"].BaseValue = value ? 1 : 0;
		}
	}

	public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
	{
		IsUpgradedReward = cardSource?.IsUpgraded == true;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Player is not { } player || !Owner.IsAlive)
			return Task.CompletedTask;
#if !STS2_111
		if (!ModelDb.Card<Offertory>().IsAllowedInRun(player.RunState))
			return Task.CompletedTask;
#endif
		room.AddExtraReward(player, new OffertoryReward(player, IsUpgradedReward));
		return Task.CompletedTask;
	}
}
