using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ResonantBellPower : GraceVowPower
{
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && cardPlay.Resources.EnergySpent >= 2)
            Advance();
        return Task.CompletedTask;
    }
}
