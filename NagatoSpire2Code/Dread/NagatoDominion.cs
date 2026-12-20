using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Dread;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Dread;

public sealed class NagatoDominion : DominionModel
{
    public override LocString Description => new("ascension", "DREAD.NAGATO_SPIRE2_NAGATO.description");

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HeavyArmorPower>()];

    protected override async Task AfterEnemiesEnteredCombat(IEnumerable<Creature> creatures)
    {
        await PowerCmd.Apply<HeavyArmorPower>(new ThrowingPlayerChoiceContext(), creatures, 1m, null, null);
    }
}
