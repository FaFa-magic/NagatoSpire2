using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class EmergencyPlating() : NagatoCardModel(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TemporaryPlatingPower>(5m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<TemporaryPlatingPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["TemporaryPlatingPower"].BaseValue,
			Owner.Creature,
			this);

		await NagatoPlatingCmd.Trigger(choiceContext, Owner);
	}

	protected override void OnUpgrade() => DynamicVars["TemporaryPlatingPower"].UpgradeValueBy(2m);
}
