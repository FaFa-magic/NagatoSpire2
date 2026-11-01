using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class RecklessSalvo() : NagatoAmbushCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DamageVar(20m, ValueProp.Move), new IntVar("BlockLoss", 10)];

	protected override async Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
	}

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await CreatureCmd.LoseBlock(choiceContext, Owner.Creature, DynamicVars["BlockLoss"].BaseValue, Owner.Creature);

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);
}
