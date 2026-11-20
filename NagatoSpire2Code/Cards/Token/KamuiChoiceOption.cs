using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Basic;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public abstract class KamuiChoiceOption : NagatoChoiceOption
{
	internal CardModel SourceCard { get; set; } = null!;
	internal Creature Target { get; set; } = null!;
}

public abstract class KamuiChoiceOption<TDebuff, TBuff> : KamuiChoiceOption
	where TDebuff : PowerModel
	where TBuff : PowerModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[new PowerVar<TDebuff>(Kamui.DebuffAmount), new PowerVar<TBuff>(Kamui.BuffAmount)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromPower<TDebuff>(), HoverTipFactory.FromPower<TBuff>()];

	public override async Task OnChosen(PlayerChoiceContext choiceContext)
	{
		var state = Owner.PlayerCombatState;
		if (Target.IsAlive)
			await PowerCmd.Apply<TDebuff>(choiceContext, Target, DynamicVars[typeof(TDebuff).Name].BaseValue, Owner.Creature, SourceCard);
		if (state != null && Owner.PlayerCombatState == state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
			await PowerCmd.Apply<TBuff>(choiceContext, Owner.Creature, DynamicVars[typeof(TBuff).Name].BaseValue, Owner.Creature, SourceCard);
	}

	protected override void OnUpgrade() => DynamicVars[typeof(TBuff).Name].UpgradeValueBy(Kamui.BuffUpgrade);
}
