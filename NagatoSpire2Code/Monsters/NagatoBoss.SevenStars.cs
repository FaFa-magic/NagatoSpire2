using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

public sealed partial class NagatoBoss
{
    private static readonly string[] StarNames = ["DUBHE", "MERAK", "PHECDA", "MEGREZ", "ALIOTH", "MIZAR", "ALKAID"];
    private const int RainHits = 5;
    private static int DawnDamage => Deadly ? 16 : 14;
    private static int WardBlock => Deadly ? 36 : 30;
    private static int ThunderVigor => Deadly ? 3 : 2;
    private static int RainDamage => Deadly ? 4 : 3;
    private static int PierceDamage => Deadly ? 18 : 16;
    private static int OffbeatCount => Deadly ? 3 : 2;
    private static int JudgmentDamage => Deadly ? 28 : 24;

    private int _step;
    private int _offeredStep = -1;
    private HashSet<Player>? _waitingForTide;
    private bool _reversed;
    private bool FirstOfPair => _step % 2 == 0;
    internal int CurrentStar => (_step + (_reversed ? FirstOfPair ? 1 : -1 : 0)) % StarNames.Length;
    internal int FollowingStar => (_step + (FirstOfPair && _reversed ? 0 : 1)) % StarNames.Length;
    internal bool MayReverse => FirstOfPair && !_reversed && !IsPerformingMove && !Creature.IsStunned &&
        Creature.IsAlive && CombatState.CurrentSide == CombatSide.Player && _offeredStep == _step;

    private static string StarId(int index) => $"KAMUI_{StarNames[index]}_MOVE";
    private MoveState CurrentStarMove => (MoveState)MoveStateMachine!.States[StarId(CurrentStar)];

    internal string StarTitle(int index) =>
        L10NMonsterLookup($"{Id.Entry}.moves.KAMUI_{StarNames[index]}.title").GetFormattedText();

    internal string StarHint(int index)
    {
        var hint = new LocString("intents", $"NAGATO_SPIRE2_SEVEN_STARS_{index}.hint");
        hint.Add("Amount", index switch
        {
            0 => DawnDamage,
            1 => PreviewBlock(Creature),
            2 => ThunderVigor,
            3 => RainDamage,
            4 => PierceDamage,
            5 => OffbeatCount,
            _ => JudgmentDamage
        });
        return hint.GetFormattedText();
    }

    private static int PreviewBlock(Creature owner) => owner.CombatState is { } combat
        ? (int)Hook.ModifyBlock(combat, owner, WardBlock, ValueProp.Move, null, null, out _)
        : WardBlock;

    private MoveState[] CreateStarMoves()
    {
        MoveState Star(int index, params AbstractIntent[] intents) =>
            new(StarId(index), targets => ResolveStar(index, targets), intents) { MustPerformOnceBeforeTransitioning = true };
        MoveState[] stars =
        [
            Star(0, new SingleAttackIntent(DawnDamage), new BurnIntent(1)),
            Star(1, new WardIntent()),
            Star(2, new StarBuffIntent(true)),
            Star(3, new MultiAttackIntent(RainDamage, RainHits)),
            Star(4, new SingleAttackIntent(PierceDamage), new PierceIntent()),
            Star(5, new OffbeatIntent()),
            Star(6, new SingleAttackIntent(JudgmentDamage), new StarBuffIntent(false))
        ];
        for (int i = 0; i < stars.Length; i++)
            stars[i].FollowUpState = stars[(i + 1) % stars.Length];
        return stars;
    }

    private static LocString StarDescription(string key, int amount)
    {
        var text = new LocString("intents", $"NAGATO_SPIRE2_SEVEN_STARS_{key}.description");
        text.Add("Amount", amount);
        return text;
    }

    private sealed class WardIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            StarDescription("WARD", PreviewBlock(owner));
    }

    private sealed class StarBuffIntent(bool vigor) : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            vigor ? StarDescription("VIGOR", ThunderVigor) : StarDescription("STRENGTH", 1);
    }

    private sealed class PierceIntent() : DebuffIntent()
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            StarDescription("VULNERABLE", 1);
    }

    private sealed class OffbeatIntent : CardDebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            StarDescription("OFFBEAT", OffbeatCount);
    }

    internal async Task ShowStars(SevenStarsPower power)
    {
        if (FirstOfPair && _offeredStep != _step && !Creature.IsStunned)
        {
            _offeredStep = _step;
            _waitingForTide = CombatState.Players.Where(player => player.Creature.IsAlive).ToHashSet();
        }
        if (_waitingForTide is { Count: > 0 })
        {
            foreach (var player in CombatState.Players)
                await OfferTide(player);
        }
        NSevenStarsVfx.Show(this, CurrentStar, FollowingStar);
        NSevenStarsPanel.Refresh(this, power);
    }

    public override Task AfterCardChangedPilesLate(CardModel card, PileType oldPileType, AbstractModel? clonedBy) =>
        oldPileType == PileType.Hand && _waitingForTide is { Count: > 0 } && card.Owner is { } player
            ? OfferTide(player)
            : Task.CompletedTask;

    private async Task OfferTide(Player player)
    {
        if (!MayReverse || player.Creature.IsDead || player.PlayerCombatState is not { } state ||
            state.Phase == PlayerTurnPhase.End || state.Hand.Cards.Count >= CardPile.MaxCardsInHand ||
            _waitingForTide?.Remove(player) != true)
            return;
        var tide = CombatState.CreateCard<ReverseTide>(player);
        tide.Step = _step;
        await CardPileCmd.AddGeneratedCardToCombat(tide, PileType.Hand, null);
    }

    internal bool CanReverse(int step) => MayReverse && step == _step;

    internal async Task Reverse(int step)
    {
        if (!CanReverse(step))
            return;

        _reversed = true;
        SetMoveImmediate(CurrentStarMove, forceTransition: true);
        NagatoDecreeVfx.Intercept(this);
        NSevenStarsVfx.Show(this, CurrentStar, FollowingStar);
        NSevenStarsPanel.Refresh(this, Creature.GetPower<SevenStarsPower>());
        await RemoveTides();
    }

    private async Task RemoveTides()
    {
        _waitingForTide = null;
        foreach (var player in CombatState.Players)
        {
            if (player.PlayerCombatState is not { } state)
                continue;
            var cards = state.AllCards.OfType<ReverseTide>()
                .Where(c => c.Step == _step && c.Pile is { Type: not (PileType.Play or PileType.Exhaust) }).ToArray();
            if (cards.Length != 0)
                await CardPileCmd.RemoveFromCombat(cards);
        }
    }

    private async Task ResolveStar(int index, IReadOnlyList<Creature> targets)
    {
        bool extra = CombatState.CurrentSide == CombatSide.Player;
        var move = NextMove;
        NSevenStarsVfx.Trigger(this, index, extra);
        if (FirstOfPair && !_reversed)
            await RemoveTides();
        if (Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return;

        var context = new BlockingPlayerChoiceContext();
        if (index is 1 or 2 or 5)
        {
            NagatoDecreeVfx.Cast(this);
            await CreatureCmd.TriggerAnim(Creature, "Cast", .35f);
        }
        switch (index)
        {
            case 0:
                await Fire(DawnDamage);
                if (Creature.IsAlive)
                    await CardPileCmd.AddToCombatAndPreview<Burn>(targets.Where(t => t.IsAlive), PileType.Discard, 1, null);
                break;
            case 1:
                await CreatureCmd.GainBlock(Creature, WardBlock, ValueProp.Move, null);
                break;
            case 2:
                await PowerCmd.Apply<VigorPower>(context, Creature, ThunderVigor, Creature, null);
                break;
            case 3:
                await Fire(RainDamage, RainHits);
                break;
            case 4:
                await Fire(PierceDamage);
                if (Creature.IsAlive)
                    await PowerCmd.Apply<VulnerablePower>(context, targets.Where(t => t.IsAlive), 1m, Creature, null);
                break;
            case 5:
                NagatoDecreeVfx.Shatter(this);
                await ApplyOffbeat(targets);
                break;
            case 6:
                await Fire(JudgmentDamage, climax: true);
                if (Creature.IsAlive)
                    await PowerCmd.Apply<StrengthPower>(context, Creature, 1m, Creature, null);
                break;
        }
        if (Creature.IsDead)
            return;
        _step++;
        if (FirstOfPair)
            _reversed = false;
        move.FollowUpState = CurrentStarMove;
        if (!extra)
        {
            NSevenStarsVfx.Show(this, CurrentStar, FollowingStar);
            NSevenStarsPanel.Refresh(this, Creature.GetPower<SevenStarsPower>());
        }
    }

    private async Task ApplyOffbeat(IReadOnlyList<Creature> targets)
    {
        var offbeat = ModelDb.Affliction<Offbeat>();
        foreach (var player in targets)
        {
            if (player.IsDead || player.Player?.PlayerCombatState is not { } state)
                continue;
            var cards = state.DrawPile.Cards.Where(offbeat.CanAfflict)
                .Where(card => Hook.ShouldAfflict(CombatState, card, offbeat)).Take(OffbeatCount).ToArray();
            await CardCmd.AfflictAndPreview<Offbeat>(cards, 1m);
        }
    }
}
