using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class TwinSalvoPower : NagatoPowerModel
{
    private const int Limit = 2;
    private int _attacks;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Remaining;
    internal int Remaining => Math.Max(0, Limit - _attacks);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card.Owner != Owner.Player || card.Type != CardType.Attack || Remaining > 0;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && cardPlay.Card.Type == CardType.Attack && cardPlay.IsFirstInSeries)
        {
            _attacks += cardPlay.PlayCount;
            InvokeDisplayAmountChanged();
            if (Remaining == 0)
                Flash();
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (_attacks != 0)
        {
            _attacks = 0;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }
}
