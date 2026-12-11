using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class FlagshipEnergyOrder() : NagatoChoiceOption(nameof(FlagshipCommand))
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	public override async Task OnChosen(PlayerChoiceContext choiceContext)
	{
		if (Owner.Creature.CombatState is not { } combat)
			return;

		await PowerCmd.Apply<EnergyNextTurnPower>(
			choiceContext,
			combat.Players.Where(player => !player.Creature.IsDead).Select(player => player.Creature),
			DynamicVars.Energy.BaseValue,
			Owner.Creature,
			this);
	}
}
