using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class VanishingTidePower : NagatoPowerModel
{
    public const int InitialDistance = 1;
    public const int OffscreenDistance = 3;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override int DisplayAmount => Distance;
    public int Distance => Math.Max(0, Amount - 1);
    public bool Offscreen => Distance >= OffscreenDistance;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && target != null && target == Target ? 1m + 0.1m * Distance : 1m;

    public override bool ShouldAllowTargeting(Creature target) =>
        target != Owner || !Offscreen || !LocalContext.IsMe(Target);

    public static VanishingTidePower? For(Creature boss, Creature player) =>
        boss.Powers.OfType<VanishingTidePower>().FirstOrDefault(power => power.Target == player);

    public static VanishingTidePower? ForLocalPlayer(Creature boss) =>
        boss.Powers.OfType<VanishingTidePower>().FirstOrDefault(power => LocalContext.IsMe(power.Target));
}
