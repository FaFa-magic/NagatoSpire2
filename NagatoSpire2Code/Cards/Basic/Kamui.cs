using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Basic;

[RegisterCard(typeof(NagatoCardPool), FullPublicEntry = "NAGATO_SPIRE2_CARD_KAMUI_STRIKE")]
[RegisterCharacterStarterCard(typeof(NagatoCharacter), 1, Order = 3)]
public sealed class Kamui() : NagatoCardModel(0, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy)
{
	internal const int DebuffAmount = 1;
	internal const int BuffAmount = 2;
	internal const int BuffUpgrade = 2;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice, CardKeyword.Exhaust];
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<WeakPower>(DebuffAmount), new PowerVar<PlatingPower>(BuffAmount),
		new PowerVar<VulnerablePower>(DebuffAmount), new PowerVar<WindupPower>(BuffAmount)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WindupPower>()
	];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
		[.. base.ExtraRunAssetPaths, .. ModelDb.Card<KamuiGuard>().RunAssetPaths, .. ModelDb.Card<KamuiOffense>().RunAssetPaths];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		if (CombatState is not { } combat || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		KamuiChoiceOption[] options = [combat.CreateCard<KamuiGuard>(Owner), combat.CreateCard<KamuiOffense>(Owner)];
		foreach (var option in options)
		{
			option.SourceCard = this;
			option.Target = cardPlay.Target;
			if (IsUpgraded)
				CardCmd.Upgrade(option);
		}
		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["PlatingPower"].UpgradeValueBy(BuffUpgrade);
		DynamicVars["WindupPower"].UpgradeValueBy(BuffUpgrade);
	}
}
