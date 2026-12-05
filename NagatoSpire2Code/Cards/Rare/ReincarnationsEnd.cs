using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class ReincarnationsEnd() : NagatoCardModel(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state)
			return;

		int count = Math.Max(0, RitsuLibFramework.GetMaxHandSize(Owner) - state.Hand.Cards.Count);
		await CardPileCmd.Draw(choiceContext, count, Owner);

		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await PowerCmd.Apply<ExhaustHandAtTurnEndPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
	}

	protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
