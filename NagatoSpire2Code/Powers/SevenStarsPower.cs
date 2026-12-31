using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SevenStarsPower : NagatoPowerModel
{
    private int _progress;
    private bool _resolving;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => _progress;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromCard<ReverseTide>(), .. HoverTipFactory.FromAffliction<Offbeat>()];

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner.Monster is not NagatoBoss boss)
            return Task.CompletedTask;
        _progress = 0;
        InvokeDisplayAmountChanged();
        NSevenStarsPanel.Refresh(boss, this);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player && Owner.IsAlive && Owner.Monster is NagatoBoss boss
            ? boss.ShowStars(this)
            : Task.CompletedTask;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.IsDead || Owner.Monster is not NagatoBoss boss || Amount <= 0 ||
            Owner.CombatState is not { CurrentSide: CombatSide.Player } combat ||
            CombatManager.Instance.IsOverOrEnding || cardPlay.Player.Creature.CombatState != combat)
            return;

        if (cardPlay.Card.Affliction is Offbeat)
        {
            CardCmd.ClearAffliction(cardPlay.Card);
            _progress++;
        }
        _progress++;
        if (_resolving)
            return;

        _resolving = true;
        try
        {
            while (Amount > 0 && _progress >= Amount && !Owner.IsDead && !CombatManager.Instance.IsOverOrEnding)
            {
                _progress -= Amount;
                if (boss.NextMove.CanTransitionAway)
                    Owner.PrepareForNextTurn(combat.PlayerCreatures);
                if (Owner.IsStunned)
                    continue;
                Flash();
                await boss.PerformMove();
                if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.CombatState != combat)
                    return;
                Owner.PrepareForNextTurn(combat.PlayerCreatures);
                await boss.ShowStars(this);
            }
            InvokeDisplayAmountChanged();
            NSevenStarsPanel.Refresh(boss, this);
        }
        finally
        {
            _resolving = false;
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.Monster is NagatoBoss boss)
            NSevenStarsPanel.Refresh(boss, null);
        return Task.CompletedTask;
    }
}
