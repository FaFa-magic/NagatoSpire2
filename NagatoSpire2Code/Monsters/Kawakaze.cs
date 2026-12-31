using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class Kawakaze() : ShrineGuard("kawakaze")
{
    private const int NormalityCount = 2;
    private const int SealCount = 3;
    private static int IaiDamage => Deadly ? 18 : 14;
    private int _slashDamage = 17;
    private int _vigor = 20;

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 222, 208);
    public override IEnumerable<string> AssetPaths => [.. base.AssetPaths, .. NKawakazeVfx.AssetPaths];

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<SmokescreenPower>(context, Creature, 2m, Creature, null);
        await PowerCmd.Apply<PiercingEdgePower>(context, Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var dust = new MoveState("DUST_MOVE", Dust, new DustIntent());
        var slash = new MoveState("SEALING_SLASH_MOVE", SealingSlash, new SingleAttackIntent(() => _slashDamage), new SealIntent());
        var sheathe = new MoveState("SHEATHE_MOVE", Sheathe, new SheatheIntent(this));
        var iai = new MoveState("IAI_MOVE", Iai, new SingleAttackIntent(IaiDamage));
        dust.FollowUpState = slash;
        slash.FollowUpState = sheathe;
        sheathe.FollowUpState = iai;
        iai.FollowUpState = slash;
        return new MonsterMoveStateMachine([dust, slash, sheathe, iai], dust);
    }

    private async Task Dust(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CardPileCmd.AddToCombatAndPreview<Normality>(targets, PileType.Hand, NormalityCount, null);
    }

    private async Task SealingSlash(IReadOnlyList<Creature> targets)
    {
        await Strike(_slashDamage);
        _slashDamage += 4;
        if (Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return;

        var seal = ModelDb.Affliction<Sealed>();
        foreach (var target in targets)
        {
            if (target.IsDead || target.Player?.PlayerCombatState is not { } state)
                continue;

            var cards = state.DrawPile.Cards
                .Where(card => card.Affliction is not Sealed && card is not Shell { SealSuppressed: true })
                .ToList().UnstableShuffle(RunRng.CombatCardSelection)
                .OrderBy(card => card.Affliction != null)
                .Where(card => Hook.ShouldAfflict(CombatState, card, seal))
                .Take(SealCount).ToArray();
            foreach (var card in cards)
                if (card.Affliction != null)
                    CardCmd.ClearAffliction(card);
            await CardCmd.AfflictAndPreview<Sealed>(cards, 1m);
        }
    }

    private async Task Sheathe(IReadOnlyList<Creature> targets)
    {
        NKawakazeVfx.Smoke(Creature);
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<VigorPower>(context, Creature, _vigor, Creature, null);
        _vigor += 10;
        await PowerCmd.Apply<SmokescreenPower>(context, Creature, 1m, Creature, null);
    }

    private Task Iai(IReadOnlyList<Creature> targets) =>
        DamageCmd.Attack(IaiDamage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithAttackerFx(null, AttackSfx)
            .WithHitVfxNode(target => NKawakazeVfx.Slash(target, true, 0))
            .Execute(null);

    private sealed class DustIntent() : StatusIntent(NormalityCount)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = new LocString("intents", "NAGATO_SPIRE2_KAWAKAZE_DUST.description");
            text.Add("CardCount", CardCount);
            return text;
        }
    }

    private sealed class SealIntent : CardDebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = new LocString("intents", "NAGATO_SPIRE2_KAWAKAZE_SEAL.description");
            text.Add("CardCount", SealCount);
            return text;
        }
    }

    private sealed class SheatheIntent(Kawakaze guard) : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = new LocString("intents", "NAGATO_SPIRE2_KAWAKAZE_SHEATHE.description");
            text.Add("Vigor", guard._vigor);
            return text;
        }
    }
}
