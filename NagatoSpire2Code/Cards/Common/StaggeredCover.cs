using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class StaggeredCover() : NagatoCardModel(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override bool GainsBlock => true;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12m, ValueProp.Move)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state)
			return;
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var attack = CombatManager.Instance.History.CardPlaysFinished.LastOrDefault(entry =>
			entry.CardPlay.Player == Owner && entry.CardPlay.Card.Type == CardType.Attack &&
			entry.CardPlay.Card.Pile == state.DiscardPile && entry.HappenedThisTurn(combat))?.CardPlay.Card;
		if (attack != null)
			await CardPileCmd.Add(attack, state.DrawPile, CardPilePosition.Top);
	}

	protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
