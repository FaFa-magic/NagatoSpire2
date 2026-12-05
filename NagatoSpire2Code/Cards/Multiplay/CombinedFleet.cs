using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Nodes.Screens;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;

public sealed class CombinedFleet() : NagatoCardModel(2, CardType.Power, CardRarity.Rare, TargetType.AllAllies)
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1),
		new CardsVar(2)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<FlagshipPower>()];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. NNagatoFleetVoteScreen.AssetPaths,
		.. MegaCrit.Sts2.Core.Models.ModelDb.AllCharacters.Select(character => character.MerchantAnimPath)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combatState
			|| Owner.PlayerCombatState == null
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.IsDead)
			return;

		await NagatoFleetVoteCmd.ElectFlagship(choiceContext, this);
	}

	protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
