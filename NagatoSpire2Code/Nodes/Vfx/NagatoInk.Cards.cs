using MegaCrit.Sts2.Core.Models;
using Common = NagatoSpire2.NagatoSpire2Code.Cards.Common;
using Rare = NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using Uncommon = NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal sealed partial class NagatoInk
{
    internal static Action<NagatoInk>? For(AbstractModel? source) => source switch
    {
        Common.AntiAircraftBattery => static ink => ink.AntiAircraftBattery(),
        Common.Broadside => static ink => ink.Broadside(),
        Common.ResonantSalvo => static ink => ink.ResonantSalvo(),
        Common.VanguardFire => static ink => ink.VanguardFire(),
        Uncommon.FierceAsFire => static ink => ink.FierceAsFire(),
        Uncommon.RollingBarrage => static ink => ink.RollingBarrage(),
        Uncommon.SympatheticDetonation => static ink => ink.SympatheticDetonation(),
        Uncommon.TwinMountStrike => static ink => ink.TwinMountStrike(),

        Uncommon.EightfoldKagura => static ink => ink.EightfoldKagura(),
        Uncommon.CalamityPurification => static ink => ink.CalamityPurification(),
        Uncommon.SoulWelcoming => static ink => ink.SoulWelcoming(),
        Rare.SixfoldPurification => static ink => ink.SixfoldPurification(),
        Rare.ThousandfoldLitany => static ink => ink.ThousandfoldLitany(),
        Rare.ClimbMountNiitaka => static ink => ink.ClimbMountNiitaka(),
        Uncommon.EveningCalm => static ink => ink.EveningCalm(),
        Uncommon.WindCycle => static ink => ink.WindCycle(),

        Common.EmergencyPlating => static ink => ink.EmergencyPlating(),
        Uncommon.AllOrNothingArmor => static ink => ink.AllOrNothingArmor(),
        Uncommon.ArmoredReprisal => static ink => ink.ArmoredReprisal(),
        Rare.ArmoredRefit => static ink => ink.ArmoredRefit(),
        Uncommon.SteadfastGuard => static ink => ink.SteadfastGuard(),
        Uncommon.MartialBearing => static ink => ink.MartialBearing(),
        Rare.NavyHoliday => static ink => ink.NavyHoliday(),
        Rare.NoRetreat => static ink => ink.NoRetreat(),
        _ => null
    };
}
