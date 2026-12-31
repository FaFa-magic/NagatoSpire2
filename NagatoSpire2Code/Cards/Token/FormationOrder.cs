using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public abstract class FormationOrder<TPower>(string portrait) : NagatoChoiceOption(portrait) where TPower : PowerModel
{
	private StandByInFormation _source = null!;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TPower>(StandByInFormation.TargetAmount)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<TPower>()];

	internal void Bind(StandByInFormation source)
	{
		_source = source;
		DynamicVars[typeof(TPower).Name].BaseValue = source.DynamicVars[typeof(TPower).Name].BaseValue;
	}

	public override async Task OnChosen(PlayerChoiceContext choiceContext)
	{
		var creature = Owner.Creature;
		decimal missing = DynamicVars[typeof(TPower).Name].BaseValue - creature.GetPowerAmount<TPower>();
		if (missing > 0m)
			await PowerCmd.Apply<TPower>(choiceContext, creature, missing, creature, _source);
	}
}
