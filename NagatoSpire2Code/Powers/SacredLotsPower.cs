using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SacredLotsPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[NagatoHoverTips.Loading, .. HoverTipFactory.FromAffliction<Sealed>()];

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner) || Owner.IsDead || CombatManager.Instance.IsOverOrEnding ||
			Owner.Player is not { PlayerCombatState: { } state } player)
			return;
		var cards = CardFactory.GetDistinctForCombat(player,
			player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint),
			Amount, player.RunState.Rng.CombatCardGeneration).ToArray();
		if (cards.Length == 0)
			return;
		Flash();
		var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, player, canSkip: true);
		if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
			return;
		if (selected != null && cards.Contains(selected))
			CardCmd.PreviewCardPileAdd(
				await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Draw, player, CardPilePosition.Random));
		foreach (var card in cards.Where(card => card != selected))
		{
			if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
				break;
			if (card.Affliction is not Sealed)
			{
				CardCmd.ClearAffliction(card);
				await CardCmd.Afflict<Sealed>(card, 1m);
			}
			await NagatoLoadingPile.Load(choiceContext, card, generated: true);
		}
	}
}
