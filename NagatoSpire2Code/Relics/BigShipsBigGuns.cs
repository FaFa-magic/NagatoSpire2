using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

[RegisterCharacterStarterRelic(typeof(NagatoCharacter))]
[RegisterTouchOfOrobasRefinement(typeof(BigShipsBigGunsDivineMight))]
public sealed class BigShipsBigGuns : NagatoRelicModel
{
	private int _salvoCards;
	public override RelicRarity Rarity => RelicRarity.Starter;
	public override bool ShowCounter => CombatManager.Instance.IsInProgress;
	public override int DisplayAmount => SalvoCards;
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Cards", SakuraBarragePattern.CardsPerBarrage),
		new IntVar("LargeDamage", SakuraBarragePattern.LargeDamage), new IntVar("SmallDamage", SakuraBarragePattern.SmallDamage)
	];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Salvo, NagatoHoverTips.SakuraBarrage];

	[SavedProperty]
	public int SalvoCards
	{
		get => _salvoCards;
		set
		{
			AssertMutable();
			_salvoCards = Math.Clamp(value, 0, SakuraBarragePattern.CardsPerBarrage - 1);
			Status = _salvoCards == SakuraBarragePattern.CardsPerBarrage - 1 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
	}

	public override Task BeforeCombatStart()
	{
		SalvoCards = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || !cardPlay.IsAutoPlay || cardPlay.PlayIndex != 0 ||
			!NagatoLoadingPile.IsSalvo(cardPlay.Card) || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		int count = SalvoCards + 1;
		SalvoCards = count % SakuraBarragePattern.CardsPerBarrage;
		if (count < SakuraBarragePattern.CardsPerBarrage)
			return;
		Flash();
		await NagatoSakuraBarrageCmd.Fire(choiceContext, Owner, DynamicVars["LargeDamage"].BaseValue, DynamicVars["SmallDamage"].BaseValue);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		SalvoCards = 0;
		return Task.CompletedTask;
	}
}
