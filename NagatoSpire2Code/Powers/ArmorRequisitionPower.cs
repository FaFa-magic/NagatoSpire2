using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ArmorRequisitionPower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !participants.Contains(Owner) || Owner.IsDead || Owner.CombatState is not { } combat)
            return;

        decimal total = 0m;
        foreach (var player in combat.PlayerCreatures)
        {
            if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
                return;
            if (player.IsDead || player.Block <= 0)
                continue;

            int block = player.Block;
            await CreatureCmd.LoseBlock(choiceContext, player, block, Owner);
            total += block;
        }

        if (total > 0m && Owner.IsAlive)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, total, ValueProp.Unpowered, null);
        }
    }
}
