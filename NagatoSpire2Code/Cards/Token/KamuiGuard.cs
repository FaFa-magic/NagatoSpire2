using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Basic;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class KamuiGuard : KamuiChoiceOption
{
	public override bool GainsBlock => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(Kamui.BlockAmount, ValueProp.Move)];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, SourcePlay);

	protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(Kamui.UpgradeAmount);
}
