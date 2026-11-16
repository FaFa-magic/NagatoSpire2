using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class CedarPalisade() : NagatoCardModel(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override bool GainsBlock => true;
	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[new BlockVar(6m, ValueProp.Move), new PowerVar<BlockNextTurnPower>(4m)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[NagatoHoverTips.Loading, HoverTipFactory.FromPower<BlockNextTurnPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state)
			return;
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead &&
			Owner.PlayerCombatState == state && NagatoLoadingPile.GetCards(Owner).Count > 0)
			await PowerCmd.Apply<BlockNextTurnPower>(choiceContext, Owner.Creature,
				DynamicVars["BlockNextTurnPower"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Block.UpgradeValueBy(2m);
		DynamicVars["BlockNextTurnPower"].UpgradeValueBy(1m);
	}
}
