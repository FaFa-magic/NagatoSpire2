using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class Warhead() : NagatoCardModel(0, CardType.Status, CardRarity.Status, TargetType.AnyEnemy)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();
	public override TargetType TargetType => IsUpgraded ? TargetType.AllEnemies : TargetType.AnyEnemy;
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VulnerablePower>(1m)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (IsUpgraded)
		{
			if (CombatState is { } combat)
				await PowerCmd.Apply<VulnerablePower>(choiceContext, combat.GetOpponentsOf(Owner.Creature)
					.Where(creature => creature.IsAlive), DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
			return;
		}
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target,
			DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade() { }
}
