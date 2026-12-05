using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class EightfoldKagura() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Exhaust,
		NagatoKeywords.Choice
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<PlatingPower>(3m),
		new IntVar("TriggerThreshold", 3),
		new CalculationBaseVar(1m),
		new CalculationExtraVar(1m),
		new CalculatedVar("CalculatedRepeat").WithMultiplier((card, _) =>
			card.Owner?.PlayerCombatState == null
				? 0
				: NagatoPlatingHistory.GetTotal(card.Owner) / 3)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromCard<PlatingOffering>(IsUpgraded),
		HoverTipFactory.FromCard<PlatingInvocation>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		int repeats = 1 + NagatoPlatingHistory.GetTotal(Owner) / DynamicVars["TriggerThreshold"].IntValue;
		var plating = combat.CreateCard<PlatingOffering>(Owner);
		plating.SourceCard = this;
		if (IsUpgraded)
			CardCmd.Upgrade(plating);

		CardModel[] options =
		[
			plating,
			combat.CreateCard<PlatingInvocation>(Owner)
		];

		for (int i = 0; i < repeats; i++)
		{
			if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
				break;

			await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
		}
	}

	protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(1m);
}
