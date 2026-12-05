using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class ImmovableAsMountain() : NagatoCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(6m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal missing = DynamicVars["PlatingPower"].BaseValue - Owner.Creature.GetPowerAmount<PlatingPower>();
		if (missing > 0m)
			await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, missing, Owner.Creature, this);

		await NagatoPlatingCmd.Trigger(choiceContext, Owner);
	}

	protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(2m);
}
