using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ReturnToFormationPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<ReturnToFormation>()];

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player?.PlayerCombatState is not { } state ||
			Owner.CombatState is not { } combat || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		int count = Amount;
		Flash();
		for (int i = 0; i < count; i++)
		{
			if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.Player.PlayerCombatState != state ||
				Owner.CombatState != combat || !Owner.Powers.Contains(this))
				break;
			var card = combat.CreateCard<ReturnToFormation>(Owner.Player);
			var result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Play, Owner.Player);
			if (result.success && !card.HasBeenRemovedFromState && card.Owner == Owner.Player && card.Pile?.Type == PileType.Play &&
				Owner.Player.PlayerCombatState == state && Owner.CombatState == combat)
				await CardCmd.AutoPlay(choiceContext, card, null);
		}
	}
}
