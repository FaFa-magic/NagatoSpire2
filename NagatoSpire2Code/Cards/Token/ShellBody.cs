using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class ShellBody() : NagatoCardModel(1, CardType.Skill, CardRarity.Token, TargetType.Self)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	internal override bool UsesDedicatedCardChrome => true;

	internal override string CustomTypePlaquePath => "res://NagatoSpire2/images/card_frames/ordnance_type_plaque.png";

	public override CardAssetProfile AssetProfile => CreateOrdnanceAssetProfile("skill");

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(4m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await PowerCmd.Apply<VigorPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["VigorPower"].BaseValue,
			Owner.Creature,
			this);

	protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(2m);
}
