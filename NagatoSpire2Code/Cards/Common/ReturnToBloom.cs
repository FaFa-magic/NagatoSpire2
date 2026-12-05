using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class ReturnToBloom() : NagatoCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override bool GainsBlock => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new BlockVar(3m, ValueProp.Move),
		new CardsVar(1)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state)
			return;

		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

		if (!CombatManager.Instance.IsOverOrEnding &&
			!Owner.Creature.IsDead &&
			Owner.PlayerCombatState == state &&
			CombatManager.Instance.History.Entries.OfType<CardExhaustedEntry>().Any(entry =>
				entry.Actor == Owner.Creature && entry.HappenedThisTurn(combat)))
			await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
	}

	protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);
}
