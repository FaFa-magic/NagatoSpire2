using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Commands;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

[RegisterCard(typeof(TokenCardPool), Inherit = true)]
public abstract class NagatoChoiceOption(string portraitName)
	: NagatoCardModel(-1, CardType.Skill, CardRarity.Token, TargetType.None, false)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	public override CardAssetProfile AssetProfile => base.AssetProfile with
	{
		PortraitPath = $"res://NagatoSpire2/images/cards/{portraitName}.png"
	};

	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. NagatoChoiceCmd.AssetPaths
	];

	public abstract Task OnChosen(PlayerChoiceContext choiceContext);
}
