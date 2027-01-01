using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Rewards;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

[RegisterCard(typeof(NagatoCardPool), StableEntryStem = "ReturnToFormation")]
public sealed class Offertory() : NagatoCardModel(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
	public override bool CanBeGeneratedInCombat => false;
#if !STS2_111
	public override bool IsAllowedInBlitz => false;
#endif

	protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(20)];
	protected override IEnumerable<string> ExtraRunAssetPaths => [.. base.ExtraRunAssetPaths, OffertoryReward.ImagePath];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await PowerCmd.Apply<OffertoryPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

	public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy) =>
		card == this && Pile?.Type == PileType.Deck
			? PlayerCmd.GainGold(DynamicVars.Gold.BaseValue, Owner)
			: Task.CompletedTask;

	public override Task AfterCombatEnd(CombatRoom room) => Pile?.Type == PileType.Deck
		? CardPileCmd.RemoveFromDeck(this)
		: Task.CompletedTask;

	protected override void OnUpgrade() => DynamicVars.Gold.UpgradeValueBy(5m);
}
