using MegaCrit.Sts2.Core.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

public sealed class TreasureTide() : FortuneCard(3)
{
	protected override RelicReward CreateReward() => new(Owner);
}
