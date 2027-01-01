using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class ShrinePillar : ModMonsterTemplate
{
    internal const string LeftSlot = "LeftPillar";
    internal const string RightSlot = "RightPillar";
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/shrine_pillar.tscn";
    private bool IsLeft => Creature.SlotName == LeftSlot;

    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool ShouldShowInCompendium => false;
    public override bool HasDeathSfx => false;
    public override bool CanChangeScale => false;
    public override bool ShouldDisappearFromDoom => false;
    public override bool ShouldFadeAfterDeath => false;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    private sealed class PillarIntent : HiddenIntent
    {
        protected override string IntentPrefix => "NAGATO_SPIRE2_PILLAR";
        public override bool HasIntentTip => true;
        public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "hidden";
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var idle = new MoveState("IDLE_MOVE", _ => Task.CompletedTask, new PillarIntent());
        idle.FollowUpState = idle;
        return new MonsterMoveStateMachine([idle], idle);
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<MinionPower>(context, Creature, 1m, Creature, null);
        if (IsLeft)
            await PowerCmd.Apply<BackAttackLeftPower>(context, Creature, 1m, Creature, null);
        else
            await PowerCmd.Apply<BackAttackRightPower>(context, Creature, 1m, Creature, null);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
        bool wasRemovalPrevented, float deathAnimLength) => ResolveDeath(creature, wasRemovalPrevented);

    internal async Task ResolveDeath(Creature creature, bool wasRemovalPrevented)
    {
        if (creature != Creature || wasRemovalPrevented)
            return;

        var guard = CombatState.Enemies.FirstOrDefault(e => e.IsAlive && (IsLeft ? e.Monster is Ikazuchi : e.Monster is Inazuma));
        if (NCombatRoom.Instance?.Background is NShrineApproach stage)
            stage.CollapsePillar(IsLeft);
        if (guard != null)
            await CreatureCmd.Stun(guard);
    }
}
