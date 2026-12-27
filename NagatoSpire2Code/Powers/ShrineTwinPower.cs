using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public abstract class ShrineTwinPower : NagatoPowerModel
{
    private const int DeathBlock = 99;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(DeathBlock, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block), HoverTipFactory.FromPower<StrengthPower>()];

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (target.CombatState?.RunModels.OfType<MultiplayerScalingModel>().FirstOrDefault() is { } scaling)
            DynamicVars.Block.BaseValue = (int)(DeathBlock * scaling.ModifyBlockMultiplicative(target, DeathBlock, ValueProp.Move, null, null));
        return Task.CompletedTask;
    }

    internal abstract Task OnFaced(Creature player);

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Owner || wasRemovalPrevented)
            return;

        var sister = CombatState.Enemies.FirstOrDefault(enemy => enemy != Owner && enemy.IsAlive && enemy.Monster is ShrineTwin);
        if (sister == null)
            return;

        await CreatureCmd.GainBlock(sister, DeathBlock, ValueProp.Move, null);
        await PowerCmd.Apply<StrengthPower>(choiceContext, sister, 5m, Owner, null);
    }
}
