using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class SustainedFire() : NagatoCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(7m, ValueProp.Move),
		new CardsVar(5)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		if (Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		while (Owner.PlayerCombatState == state &&
			!Owner.Creature.IsDead &&
			!CombatManager.Instance.IsOverOrEnding &&
			state.Hand.Cards.Count < Math.Min(DynamicVars.Cards.IntValue, RitsuLibFramework.GetMaxHandSize(Owner)))
		{
			if (await CardPileCmd.Draw(choiceContext, Owner) == null)
				break;
		}
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
