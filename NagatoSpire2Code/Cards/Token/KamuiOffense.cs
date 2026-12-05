using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Basic;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class KamuiOffense : KamuiChoiceOption
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(Kamui.VigorAmount)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		PowerCmd.Apply<VigorPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["VigorPower"].BaseValue,
			Owner.Creature,
			SourceCard);

	protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(Kamui.UpgradeAmount);
}
