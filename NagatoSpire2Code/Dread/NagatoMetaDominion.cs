using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Dread;

public sealed class NagatoMetaDominion : DominionModel
{
    public override LocString Description => new("ascension", "DREAD.NAGATO_SPIRE2_NAGATO_META.description");

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DoomPower>()];

    protected override async Task AfterPlayersEnteredCombat(IReadOnlyList<Player> players)
    {
        var context = new ThrowingPlayerChoiceContext();
        foreach (var player in players)
        {
            var creature = player.Creature;
            decimal doom = decimal.Floor(creature.CurrentHp * 0.3m);
            if (doom > 0 && !creature.IsDead)
                await PowerCmd.Apply<DoomPower>(context, creature, doom, null, null);
        }
    }
}
