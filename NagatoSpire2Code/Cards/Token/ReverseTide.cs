using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class ReverseTide() : ModCardTemplate(0, CardType.Status, CardRarity.Status, TargetType.Self)
{
    internal const string TidePortraitPath = "res://NagatoSpire2/images/cards/ReverseTide.png";
    internal int Step { get; set; } = -1;
    private NagatoBoss? Boss => CombatState?.Enemies.Select(enemy => enemy.Monster)
        .OfType<NagatoBoss>().FirstOrDefault(boss => boss.IsKamui);

    public override CardPoolModel VisualCardPool => ModelDb.CardPool<StatusCardPool>();
    public override CardAssetProfile AssetProfile => new(PortraitPath: TidePortraitPath);
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override bool IsPlayable => Boss?.CanReverse(Step) == true;
    public override bool ShouldAfflict(CardModel card, AfflictionModel affliction) => card != this;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        cardPlay.IsFirstInSeries && Boss is { } boss ? boss.Reverse(Step) : Task.CompletedTask;
}
