using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class BlossomGracePower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<RegenPower>()];

    internal bool Affects(Creature player) => Owner.IsAlive && player.IsAlive &&
        player.GetPower<GraceVowPower>()?.Fulfilled != true;

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Attack || !Affects(cardPlay.Player.Creature))
            return;

        Flash();
        await PowerCmd.Apply<RegenPower>(new ThrowingPlayerChoiceContext(), cardPlay.Player.Creature, Amount, Owner, null);
    }
}
