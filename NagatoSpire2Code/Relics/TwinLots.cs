using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class TwinLots : NagatoRelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(NagatoKeywords.Choice)];

	internal bool UseForChoice()
	{
		if (IsMelted || Status == RelicStatus.Disabled)
			return false;
		Status = RelicStatus.Disabled;
		Flash();
		return true;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}
}
