using MegaCrit.Sts2.Core.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

public sealed class KnotUntied() : FortuneCard(2)
{
	protected override CardRemovalReward CreateReward() => new(Owner);
}
