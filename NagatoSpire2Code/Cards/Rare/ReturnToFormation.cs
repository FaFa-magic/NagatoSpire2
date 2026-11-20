using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class ReturnToFormation() : NagatoCardModel(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(2m), new PowerVar<WindupPower>(2m)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromPower<PlatingPower>(), HoverTipFactory.FromPower<WindupPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, DynamicVars["PlatingPower"].BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<WindupPower>(choiceContext, Owner.Creature, DynamicVars["WindupPower"].BaseValue, Owner.Creature, this);
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
	{
		if (player == Owner && Pile?.Type != PileType.Hand &&
			CombatManager.Instance.History.CardPlaysFinished.Any(entry => entry.CardPlay.Card == this && entry.HappenedLastPlayerTurn(player)))
			await CardPileCmd.Add(this, PileType.Hand);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["PlatingPower"].UpgradeValueBy(1m);
		DynamicVars["WindupPower"].UpgradeValueBy(1m);
	}
}
