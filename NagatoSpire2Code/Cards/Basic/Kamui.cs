using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Basic;

[RegisterCharacterStarterCard(typeof(NagatoCharacter), 1, Order = 3)]
public sealed class Kamui() : NagatoCardModel(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
	internal const decimal VigorAmount = 4m;
	internal const decimal BlockAmount = 4m;
	internal const decimal UpgradeAmount = 2m;

	public override bool GainsBlock => true;

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		NagatoKeywords.Choice,
		CardKeyword.Retain,
		NagatoKeywords.Readiness
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<VigorPower>(VigorAmount),
		new BlockVar(BlockAmount, ValueProp.Move)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. ModelDb.Card<KamuiOffense>().RunAssetPaths,
		.. ModelDb.Card<KamuiGuard>().RunAssetPaths
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		KamuiChoiceOption[] options =
		[
			combat.CreateCard<KamuiOffense>(Owner),
			combat.CreateCard<KamuiGuard>(Owner)
		];

		foreach (var option in options)
		{
			option.SourceCard = this;
			option.SourcePlay = cardPlay;
			if (IsUpgraded)
				CardCmd.Upgrade(option);
		}

		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["VigorPower"].UpgradeValueBy(UpgradeAmount);
		DynamicVars.Block.UpgradeValueBy(UpgradeAmount);
	}
}
