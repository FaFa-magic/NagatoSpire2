using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class BlossomGracePower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<RegenPower>()];

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !props.IsPoweredAttack())
            return;

        int damage = cardSource != null && target.HasPower<LunarCyclePower>() ? result.IntendedHpLoss : result.UnblockedDamage;
        if (damage <= 0)
            return;

        var player = dealer?.Player ?? dealer?.PetOwner;
        if (player?.Creature.IsAlive != true)
            return;

        Flash();
        await PowerCmd.Apply<RegenPower>(choiceContext, player.Creature, Amount, Owner, null);
    }
}
