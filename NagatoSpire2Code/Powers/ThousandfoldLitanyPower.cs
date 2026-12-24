using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ThousandfoldLitanyPower : NagatoPowerModel
{
	private (CardPile Pile, int Count)[] _piles = [];

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (target.Player?.PlayerCombatState is { } state)
			_piles = state.AllPiles.Where(pile => pile.IsCombatPile && pile.Type != PileType.Play)
				.Select(pile => (pile, pile.Cards.Count)).ToArray();
		return Task.CompletedTask;
	}

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Amount <= 0 ||
			(card.Owner != Owner.Player && oldPileType != PileType.None) || card.Pile?.Type == oldPileType)
			return;

		int changes = 0;
		for (int i = 0; i < _piles.Length; i++)
		{
			int count = _piles[i].Pile.Cards.Count;
			changes += Math.Abs(count - _piles[i].Count);
			_piles[i].Count = count;
		}
		if (changes == 0)
			return;

		Flash();
		await PowerCmd.Apply<TemporaryPlatingPower>(new BlockingPlayerChoiceContext(), Owner, changes * Amount, Owner, null);
	}
}
