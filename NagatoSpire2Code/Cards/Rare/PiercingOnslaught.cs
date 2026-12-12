using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class PiercingOnslaught()
	: NagatoCardModel(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice, CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(8m, ValueProp.Move),
		new DamageVar("BroadsideDamage", 6m, ValueProp.Move),
		new RepeatVar(2)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromCard<OpeningConcentration>(),
		HoverTipFactory.FromCard<OpeningBroadside>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state ||
			CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			return;

		var focused = combat.CreateCard<OpeningConcentration>(Owner);
		var broadside = combat.CreateCard<OpeningBroadside>(Owner);
		focused.Bind(cardPlay, DynamicVars.Damage.BaseValue);
		broadside.Bind(cardPlay, DynamicVars["BroadsideDamage"].BaseValue);

		CardModel[] options = [focused, broadside];
		for (int i = 0; i < DynamicVars.Repeat.IntValue; i++)
		{
			if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
				break;

			await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
		}
	}

	public override Task BeforeCombatStart() => Pile?.IsCombatPile == true
		? CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), this, null)
		: Task.CompletedTask;

	protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1m);
}
