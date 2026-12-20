using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.CardPiles;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class ReturningBlade() : NagatoCardModel(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	private CardModel? _swapAfterPlay;

	public override bool GainsBlock => true;
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
	protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

	internal async Task AfterPlatingTriggered(PlayerChoiceContext choiceContext)
	{
		if (_swapAfterPlay != null || Owner.PlayerCombatState is not { } state || state.DrawPile.IsEmpty ||
			Pile is not { IsCombatPile: true } source || source == state.DrawPile ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		var pileTitle = ModCardPileRegistry.TryGetByPileType(source.Type, out var definition)
			? definition.Title
			: new LocString("cards", $"{Id.Entry}.pile.{source.Type}");
		var prompt = SelectionScreenPrompt;
		prompt.Add("SourcePile", pileTitle.Exists() ? pileTitle.GetFormattedText() : source.Type.ToString());
		prompt.Add("CardName", Title);
		var selected = (await CardSelectCmd.FromCombatPile(choiceContext, state.DrawPile, Owner,
			new CardSelectorPrefs(prompt, 1))).FirstOrDefault();
		if (selected == null || selected.Pile != state.DrawPile || Pile != source ||
			Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		if (source == state.PlayPile)
			_swapAfterPlay = selected;
		else
			await Swap(source, state.DrawPile, selected);
	}

	public override async Task AfterCardChangedPilesLate(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (card != this || oldPileType != PileType.Play || _swapAfterPlay is not { } selected)
			return;

		_swapAfterPlay = null;
		if (Owner.PlayerCombatState is { } state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding &&
			Pile is { IsCombatPile: true } source && source != state.DrawPile && selected.Pile == state.DrawPile)
			await Swap(source, state.DrawPile, selected);
	}

	private async Task Swap(CardPile source, CardPile draw, CardModel selected)
	{
		int sourceIndex = source.Cards.IndexOf(this);
		int drawIndex = draw.Cards.IndexOf(selected);
		if (source.Type == NagatoLoadingPile.PileType && this.Capability<LoadingCardCapability>() is { } slot)
			selected.GetOrCreateCapability<LoadingCardCapability>().Set(slot.Sequence, Math.Max(0, NagatoLoadingPile.GetCurrentCost(selected)));

		var ui = source.Type == PileType.Hand && LocalContext.IsMe(Owner) ? NCombatRoom.Instance?.Ui : null;
		var node = ui == null ? null : NCard.FindOnTable(this, PileType.Hand);
		if (ui != null && node != null)
		{
			if (ui.PlayQueue.IsAncestorOf(node))
				ui.PlayQueue.RemoveCardFromQueueForCancellation(node, forceReturnToHand: true);
			ui.Hand.TryCancelCardPlay(this);
		}

		NNagatoDrawPilePreviews.RememberTransformation(selected, this);
		source.RemoveInternal(this);
		draw.RemoveInternal(selected);
		source.AddInternal(selected, sourceIndex);
		draw.AddInternal(this, drawIndex);
		source.InvokeCardAddFinished();
		draw.InvokeCardAddFinished();

		if (ui != null && node != null)
		{
			node.Model = selected;
			node.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
			if (ui.Hand.GetCardHolder(selected) is NHandCardHolder holder)
			{
				var container = ui.Hand.CardHolderContainer;
				if (holder.GetParent() == container)
				{
					int index = source.Cards.Take(sourceIndex).Count(card => ui.Hand.GetCardHolder(card)?.GetParent() == container);
					if (holder.GetIndex() != index)
					{
						container.MoveChild(holder, index);
						ui.Hand.ForceRefreshCardIndices();
					}
				}
				holder.UpdateCard();
			}
		}

		await Hook.AfterCardChangedPiles(Owner.RunState, CombatState, this, source.Type, null);
		await Hook.AfterCardChangedPiles(Owner.RunState, CombatState, selected, draw.Type, null);
	}

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_swapAfterPlay = null;
	}

	protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
