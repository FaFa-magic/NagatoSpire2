using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SixfoldPurificationPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	public override PowerAssetProfile AssetProfile => new(
		IconPath: ModelDb.Power<DarkEmbracePower>().PackedIconPath,
		BigIconPath: ModelDb.Power<DarkEmbracePower>().ResolvedBigIconPath);
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		var player = cardPlay.Player;
		if (player != Owner.Player || Owner.IsDead || player.PlayerCombatState is not { } state ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		bool exhaustHand = !cardPlay.IsAutoPlay && cardPlay.IsFirstInSeries &&
			CombatManager.Instance.History.CardPlaysStarted.Count(entry => entry.CardPlay.Player == player &&
				!entry.CardPlay.IsAutoPlay && entry.CardPlay.IsFirstInSeries && entry.HappenedThisTurn(Owner.CombatState)) == 6;

		Flash();
		await CardPileCmd.Draw(choiceContext, Amount, player);
		if (!exhaustHand)
			return;

		foreach (var card in state.Hand.Cards.ToArray())
		{
			if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
				break;
			if (card.Pile == state.Hand)
				await CardCmd.Exhaust(choiceContext, card);
		}
	}
}
