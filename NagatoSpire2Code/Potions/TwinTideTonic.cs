using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Potions;

public sealed class TwinTideTonic : NagatoPotionModel
{
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(4m), new PowerVar<WindupPower>(4m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(NagatoKeywords.Choice),
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromPower<WindupPower>()
	];

	protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
	{
		AssertValidForTargetedPotion(target);
		if (target.Player is not { } player || target.CombatState is not { } combat)
			return;

		var plating = combat.CreateCard<TideWard>(player);
		var windup = combat.CreateCard<TideSurge>(player);
		plating.Bind(this);
		windup.Bind(this);
		await NagatoChoiceCmd.Choose(choiceContext, player, [plating, windup]);
	}
}
