using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class Broadside() : NagatoCardModel(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
	protected override bool ShouldGlowGoldInternal => EnergyCost.GetWithModifiers(CostModifiers.All) == 0;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(6m, ValueProp.Move),
		new CardsVar(1),
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combat)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead && Owner.PlayerCombatState == state)
			await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card != this || CombatState is not { } combat || Owner?.PlayerCombatState == null)
			return false;

		int playedThisTurn = CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
			entry.CardPlay.Player == Owner && entry.HappenedThisTurn(combat));
		if (playedThisTurn <= 0)
			return false;

		modifiedCost += playedThisTurn * DynamicVars.Energy.BaseValue;
		return true;
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1);
		DynamicVars.Damage.UpgradeValueBy(3m);
	}
}
