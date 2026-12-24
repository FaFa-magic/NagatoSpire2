using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class OpeningEnergy() : NagatoChoiceOption(nameof(PiercingOnslaught))
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	public override Task OnChosen(PlayerChoiceContext choiceContext) =>
		Owner.PlayerCombatState?.Phase == PlayerTurnPhase.None && Owner.Creature.CombatState?.CurrentSide == CombatSide.Player
			? PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this)
			: PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
}
