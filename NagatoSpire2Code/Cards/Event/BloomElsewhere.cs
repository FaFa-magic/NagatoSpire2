using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

public sealed class BloomElsewhere() : FortuneCard(0)
{
	protected override CardUpgradeReward CreateReward() => new(Owner);
}
