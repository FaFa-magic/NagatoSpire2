using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class GunneryDrills()
	: NagatoSalvageCardModel(2, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy, 3)
{
	private bool _hasFatalThisCombat;

	[SavedProperty]
	public bool HasFatalThisCombat
	{
		get => _hasFatalThisCombat;
		set
		{
			AssertMutable();
			_hasFatalThisCombat = value;
		}
	}

	public override int MaxUpgradeLevel => int.MaxValue;

	protected override bool ShouldExtendSalvage => HasFatalThisCombat;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new DamageVar(3m, ValueProp.Move),
		new IntVar("Hits", 3)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.Fatal)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.WithHitCount(DynamicVars["Hits"].IntValue)
			.FromCard(this, cardPlay)
			.TargetingRandomOpponents(combat)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
	}

	public override Task BeforeCombatStart()
	{
		HasFatalThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		HasFatalThisCombat = false;
	}

	public override Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (cardSource == this &&
			dealer == Owner.Creature &&
			target.Side == CombatSide.Enemy &&
			result.WasTargetKilled &&
			target.Powers.All(power => power.ShouldOwnerDeathTriggerFatal()))
		{
			HasFatalThisCombat = true;
			if (DeckVersion is GunneryDrills { HasBeenRemovedFromState: false, Pile.Type: PileType.Deck } deckCard)
				deckCard.HasFatalThisCombat = true;
		}

		return Task.CompletedTask;
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(1m);
		DynamicVars["Hits"].UpgradeValueBy(1m);
	}
}
