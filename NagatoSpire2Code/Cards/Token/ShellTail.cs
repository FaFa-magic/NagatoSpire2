using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class ShellTail() : NagatoCardModel(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	internal override bool UsesDedicatedCardChrome => true;

	internal override string CustomTypePlaquePath => "res://NagatoSpire2/images/card_frames/ordnance_type_plaque.png";

	public override CardAssetProfile AssetProfile => CreateOrdnanceAssetProfile("power");

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ShellTailPower>(50m)];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await PowerCmd.Apply<ShellTailPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["ShellTailPower"].BaseValue,
			Owner.Creature,
			this);

	protected override void OnUpgrade() => DynamicVars["ShellTailPower"].UpgradeValueBy(25m);
}
