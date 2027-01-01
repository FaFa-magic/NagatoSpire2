using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(InkStainedSteelSakura))]
public sealed class ShrineGuardElite : ModEncounterTemplate
{
    internal const int SupportInterval = 3;
    internal const int SupportHits = 4;
    private int _wave;
    private ICombatState? _enemyTurn;
    internal int WavesRemaining => 2 - _wave;
    internal int SupportCountdown { get; private set; } = SupportInterval;
    internal int SupportStrength { get; private set; }
    internal int SupportDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 3, 2) + SupportStrength;

    public static void Register() => ModHelper.SubscribeForCombatStateHooks(MainFile.ModId + ".shrine_guard",
        combat => combat.Encounter is ShrineGuardElite encounter ? [encounter] : []);

    protected override bool UseActCombatBackground => false;
    public override RoomType RoomType => RoomType.Elite;
    public override bool IsValidForAct(ActModel act) => act is InkStainedSteelSakura;
    public override bool FullyCenterPlayers => true;
    public override float GetCameraScaling() => 0.8f;
    public override Vector2 GetCameraOffset() => Vector2.Down * 40f;
    public override IReadOnlyList<string> Slots => [ShrinePillar.LeftSlot, "Left", "Right", ShrinePillar.RightSlot, "Approach"];
    public override EncounterAssetProfile AssetProfile => new(
        EncounterScenePath: "res://NagatoSpire2/scenes/encounters/shrine_guard_elite.tscn",
        BackgroundScenePath: InkStainedSteelSakura.CombatBackgroundDirectory + "shrine_approach.tscn",
        BackgroundLayersDirectoryPath: InkStainedSteelSakura.CombatBackgroundLayersDirectory);

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<Ikazuchi>(), ModelDb.Monster<Inazuma>(), ModelDb.Monster<ShrinePillar>(),
            ModelDb.Monster<Kawakaze>(), ModelDb.Monster<Mutsu>()];

    public override IEnumerable<string> ExtraAssetPaths =>
        [.. ModelDb.Monster<Kawakaze>().AssetPaths, .. ModelDb.Monster<Mutsu>().AssetPaths,
            NMutsuSupport.PortraitPath, .. NMutsuShellVfx.AssetPaths];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [
            (ModelDb.Monster<ShrinePillar>().ToMutable(), ShrinePillar.LeftSlot),
            (ModelDb.Monster<Ikazuchi>().ToMutable(), "Left"),
            (ModelDb.Monster<Inazuma>().ToMutable(), "Right"),
            (ModelDb.Monster<ShrinePillar>().ToMutable(), ShrinePillar.RightSlot)
        ];

    public override bool ShouldStopCombatFromEnding() => WavesRemaining > 0;

    private static decimal DirectionMultiplier(Creature? target) =>
        target?.GetPower<SurroundedPower>()?.Facing == SurroundedPower.Direction.Left ? 1.5m : 1m;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        SupportCountdown == 0 && dealer == null && cardSource == null && props == ValueProp.Move
            ? DirectionMultiplier(target) : 1m;

    internal int PreviewSupportDamage(Creature target)
    {
        if (target.CombatState is not { } combat)
            return SupportDamage;

        var damage = Hook.ModifyDamage(combat.RunState, combat, target, null, SupportDamage, ValueProp.Move,
            null, null, ModifyDamageHookType.Additive | ModifyDamageHookType.Multiplicative, CardPreviewMode.None, out _);
        if (SupportCountdown != 0)
            damage *= DirectionMultiplier(target);
        return (int)Hook.ModifyDamage(combat.RunState, combat, target, null, damage, ValueProp.Move,
            null, null, ModifyDamageHookType.Cap, CardPreviewMode.None, out _);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (WavesRemaining <= 0 || !combatState.PlayerCreatures.Any(player => player.IsAlive))
            return;

        if (side == CombatSide.Enemy)
        {
            _enemyTurn = combatState;
            return;
        }

        if (side != CombatSide.Player)
            return;
        if (combatState.Enemies.Any(enemy => enemy.IsAlive))
        {
            NMutsuSupport.Refresh(this, combatState);
            return;
        }

        if (_wave == 0)
            foreach (var player in combatState.PlayerCreatures)
                await PowerCmd.Remove<SurroundedPower>(player);
        else
            NMutsuSupport.Dismiss(combatState);

        await ShrineAdvance.Move(combatState, _wave + 1);
        if (!combatState.IsLiveCombat() || CombatManager.Instance.IsOverOrEnding)
            return;

        MonsterModel next = _wave == 0 ? ModelDb.Monster<Kawakaze>() : ModelDb.Monster<Mutsu>();
        await CreatureCmd.Add(next.ToMutable(), combatState, CombatSide.Enemy, "Approach");
        _wave++;
        if (WavesRemaining > 0)
            NMutsuSupport.Refresh(this, combatState);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || _enemyTurn is not { } combat)
            return;

        _enemyTurn = null;
        if (WavesRemaining <= 0 || !combat.PlayerCreatures.Any(player => player.IsAlive))
            return;

        if (--SupportCountdown == 0)
        {
            await Bombard(choiceContext, combat);
            SupportStrength++;
            SupportCountdown = SupportInterval;
        }
        NMutsuSupport.Refresh(this, combat);
    }

    private async Task Bombard(PlayerChoiceContext context, ICombatState combat)
    {
        for (int hit = 0; hit < SupportHits; hit++)
        {
            var targets = combat.PlayerCreatures.Where(player => player.IsAlive).ToArray();
            if (targets.Length == 0 || CombatManager.Instance.IsOverOrEnding)
                break;

            NMutsuShellVfx.Launch(combat, targets, hit);
            await Cmd.CustomScaledWait(NMutsuShellVfx.FastFlight, NMutsuShellVfx.Flight);
            if (!combat.IsLiveCombat() || CombatManager.Instance.IsOverOrEnding)
                return;
            await CreatureCmd.Damage(context, targets, SupportDamage, ValueProp.Move, null!);
        }
    }
}
