using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FlagshipPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new CardsVar(2)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(NagatoKeywords.Choice)];

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player?.PlayerCombatState is not { } state)
			return;
		int count = Amount;
		for (int i = 0; i < count && Owner.Player.PlayerCombatState == state && !Owner.IsDead &&
			!CombatManager.Instance.IsOverOrEnding && Owner.Powers.Contains(this); i++)
		{
			Flash();
			CardModel[] options = [CombatState.CreateCard<FlagshipEnergyOrder>(Owner.Player), CombatState.CreateCard<FlagshipDrawOrder>(Owner.Player)];
			await NagatoChoiceCmd.Choose(choiceContext, Owner.Player, options);
		}
	}
}
