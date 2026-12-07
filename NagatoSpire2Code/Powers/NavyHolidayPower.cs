using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class NavyHolidayPower : NagatoPowerModel
{
	protected override bool UsesPackedIcon => true;

	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromPower<PlatingPower>(), HoverTipFactory.FromPower<WindupPower>()];

	internal static int GetTriggerCount(Creature creature, int available, int baseCount = 1)
	{
		int actualBase = Math.Min(baseCount, available);
		if (available <= actualBase || creature.GetPower<NavyHolidayPower>() is not { Amount: > 0 } holiday)
			return actualBase;

		holiday.Flash();
		return actualBase + Math.Min(holiday.Amount, available - actualBase);
	}
}
