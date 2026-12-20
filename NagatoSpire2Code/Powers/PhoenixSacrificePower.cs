using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class PhoenixSacrificePower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    private bool BelowHalf => Owner.IsAlive && Owner.CurrentHp * 2 < Owner.MaxHp;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => !BelowHalf;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && BelowHalf && Owner.Monster is TaihouMeta taihou)
            return taihou.PrepareAwakening();
        return Task.CompletedTask;
    }
}
