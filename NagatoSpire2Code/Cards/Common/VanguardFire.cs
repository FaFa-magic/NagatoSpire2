using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class VanguardFire() : NagatoCardModel(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(12m, ValueProp.Move),
		new CardsVar(1),
		new EnergyVar(2)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		var state = Owner.PlayerCombatState;
		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		if (state == null ||
			Owner.PlayerCombatState != state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		var card = (await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner)).FirstOrDefault();
		if (Owner.PlayerCombatState != state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding ||
			card == null ||
			card.Owner != Owner ||
			card.HasBeenRemovedFromState ||
			card.EnergyCost.CostsX ||
			card.EnergyCost.Canonical < 0)
			return;

		card.EnergyCost.AddThisTurn(-DynamicVars.Energy.IntValue);
		card.InvokeEnergyCostChanged();
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}
