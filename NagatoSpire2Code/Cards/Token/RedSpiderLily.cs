using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class RedSpiderLily() : ModCardTemplate(1, CardType.Status, CardRarity.Status, TargetType.None)
{
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<StatusCardPool>();
    public override CardAssetProfile AssetProfile => new(PortraitPath: "res://NagatoSpire2/images/cards/RedSpiderLily.png");
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Pile is not { Type: PileType.Hand } hand || target != Owner.Creature || props.HasFlag(ValueProp.Unblockable))
            return 1m;

        var lilies = hand.Cards.OfType<RedSpiderLily>();
        return lilies.FirstOrDefault() == this ? 1m + 0.2m * lilies.Count() : 1m;
    }
}
