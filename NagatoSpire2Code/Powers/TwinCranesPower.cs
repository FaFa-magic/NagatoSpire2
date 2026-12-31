using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class TwinCranesPower : GraceVowPower
{
    protected override int Required => 2;

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && cardPlay.Card.Type == CardType.Skill)
            Advance();
        return Task.CompletedTask;
    }
}
