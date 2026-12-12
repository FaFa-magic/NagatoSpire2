using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class Warhead() : NagatoCardModel(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	internal override bool UsesDedicatedCardChrome => true;

	internal override string CustomTypePlaquePath => "res://NagatoSpire2/images/card_frames/ordnance_type_plaque.png";

	public override CardAssetProfile AssetProfile => CreateOrdnanceAssetProfile("attack");

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(3m, ValueProp.Move),
		new PowerVar<VulnerablePower>(1m)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combat)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || CombatState != combat)
			return;

		var enemies = combat.GetOpponentsOf(Owner.Creature)
			.Where(creature => creature.IsAlive)
			.ToArray();

		if (enemies.Length > 0)
			await PowerCmd.Apply<VulnerablePower>(
				choiceContext,
				enemies,
				DynamicVars["VulnerablePower"].BaseValue,
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
