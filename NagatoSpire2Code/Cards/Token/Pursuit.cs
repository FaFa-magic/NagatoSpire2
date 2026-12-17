using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class Pursuit() : ModCardTemplate(1, CardType.Status, CardRarity.Status, TargetType.Self)
{
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<StatusCardPool>();
    public override CardAssetProfile AssetProfile => new(PortraitPath: "res://NagatoSpire2/images/cards/Pursuit.png");
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<VanishingTidePower>(), EnergyHoverTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState?.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is NagatoMeta)?.Monster is NagatoMeta boss)
            await boss.Pursue(choiceContext, this);

        EnergyCost.AddThisCombat(DynamicVars.Energy.IntValue);
        InvokeEnergyCostChanged();
    }
}
