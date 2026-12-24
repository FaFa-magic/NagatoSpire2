using MegaCrit.Sts2.Core.Localization.DynamicVars;
using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

public sealed class EnduringSpring() : FortuneCard(1)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(MaxHpReward.Amount)];

	protected override IEnumerable<string> ExtraRunAssetPaths => [.. base.ExtraRunAssetPaths, MaxHpReward.ImagePath];

	protected override MaxHpReward CreateReward() => new(Owner);
}
