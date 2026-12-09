using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class LoadingBell : NagatoRelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Loading];

	internal async Task AfterPowerLoaded(PlayerChoiceContext choiceContext)
	{
		Flash();
		await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
	}
}
