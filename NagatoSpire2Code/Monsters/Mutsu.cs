using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class Mutsu() : ShrineGuard("mutsu")
{
    internal const string CannonSfx = "event:/sfx/enemy/enemy_attacks/magi_knight/magi_knight_attack_bomb";
    protected override string AttackSfx => CannonSfx;
    private static int SalvoDamage => Deadly ? 6 : 5;
    private const int SalvoHits = 4;
    private const int ShellDamage = 22;

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 350, 320);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<HeavyArmorPower>(context, Creature, 2m, Creature, null);
        await PowerCmd.Apply<ArmorRequisitionPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<SteelArsenalPower>(context, Creature, 1m, Creature, null);
        if (CombatState.Encounter is ShrineGuardElite { SupportStrength: > 0 } encounter)
            await PowerCmd.Apply<StrengthPower>(context, Creature, encounter.SupportStrength, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Salvo(string id) => new(id, _ => Strike(SalvoDamage, SalvoHits), new MultiAttackIntent(SalvoDamage, SalvoHits));
        MoveState Shell(string id) => new(id, _ => Strike(ShellDamage), new SingleAttackIntent(ShellDamage));
        MoveState Repair(string id) => new(id, Refit, new HealIntent(), new BuffIntent());

        MoveState[] cycle =
        [
            Salvo("STRIKE_MOVE"), Shell("HEAVY_SHELL_MOVE"), Repair("REFIT_MOVE"),
            Shell("HEAVY_SHELL_MOVE_2"), Salvo("STRIKE_MOVE_2"), Repair("REFIT_MOVE_2")
        ];
        for (int i = 0; i < cycle.Length; i++)
            cycle[i].FollowUpState = cycle[(i + 1) % cycle.Length];
        return new MonsterMoveStateMachine(cycle, cycle[0]);
    }

    private async Task Refit(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", .45f);
        await CreatureCmd.Heal(Creature, 30m * CombatState.Players.Count);
        await PowerCmd.Apply<ArtifactPower>(new ThrowingPlayerChoiceContext(), Creature, 3m, Creature, null);
    }
}
