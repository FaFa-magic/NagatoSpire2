using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(InkStainedSteelSakura))]
public sealed class ShrineGuardElite : ModEncounterTemplate
{
    private int _wave;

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
        [.. ModelDb.Monster<Kawakaze>().AssetPaths, .. ModelDb.Monster<Mutsu>().AssetPaths];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [
            (ModelDb.Monster<ShrinePillar>().ToMutable(), ShrinePillar.LeftSlot),
            (ModelDb.Monster<Ikazuchi>().ToMutable(), "Left"),
            (ModelDb.Monster<Inazuma>().ToMutable(), "Right"),
            (ModelDb.Monster<ShrinePillar>().ToMutable(), ShrinePillar.RightSlot)
        ];

    public override bool ShouldStopCombatFromEnding() => _wave < 2;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || _wave >= 2 || combatState.Enemies.Any(enemy => enemy.IsAlive) ||
            !combatState.PlayerCreatures.Any(player => player.IsAlive))
            return;

        if (_wave == 0)
            foreach (var player in combatState.PlayerCreatures)
                await PowerCmd.Remove<SurroundedPower>(player);

        await ShrineAdvance.Move(combatState, _wave + 1);
        if (!combatState.IsLiveCombat() || CombatManager.Instance.IsOverOrEnding)
            return;

        MonsterModel next = _wave == 0 ? ModelDb.Monster<Kawakaze>() : ModelDb.Monster<Mutsu>();
        await CreatureCmd.Add(next.ToMutable(), combatState, CombatSide.Enemy, "Approach");
        _wave++;
    }
}
