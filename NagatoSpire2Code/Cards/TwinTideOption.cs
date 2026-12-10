using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Potions;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class TwinTideOption<TPower>(string portrait) : NagatoChoiceOption where TPower : PowerModel
{
	private Creature _applier = null!;

	public override CardAssetProfile AssetProfile => base.AssetProfile with
	{
		PortraitPath = $"res://NagatoSpire2/images/cards/{portrait}.png"
	};

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TPower>(4m)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<TPower>()];

	internal void Bind(TwinTideTonic potion)
	{
		_applier = potion.Owner.Creature;
		DynamicVars[typeof(TPower).Name].BaseValue = potion.DynamicVars[typeof(TPower).Name].BaseValue;
	}

	public override async Task OnChosen(PlayerChoiceContext choiceContext) =>
		await PowerCmd.Apply<TPower>(choiceContext, Owner.Creature, DynamicVars[typeof(TPower).Name].BaseValue, _applier, null);
}
