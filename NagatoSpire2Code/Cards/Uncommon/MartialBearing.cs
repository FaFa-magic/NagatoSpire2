using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

[RegisterCard(typeof(NagatoCardPool), FullPublicEntry = "NAGATO_SPIRE2_CARD_TRIPLE_VOLLEY")]
public sealed class MartialBearing() : NagatoAmbushCardModel(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
	private bool _ambushUpgradeGranted;

	[SavedProperty]
	public bool AmbushUpgradeGranted
	{
		get => _ambushUpgradeGranted;
		set
		{
			AssertMutable();
			_ambushUpgradeGranted = value;
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[.. base.CanonicalVars, new PowerVar<StrengthPower>(1m), new PowerVar<DexterityPower>(1m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars["StrengthPower"].BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, DynamicVars["DexterityPower"].BaseValue, Owner.Creature, this);
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card != this)
			return;
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -DynamicVars["StrengthPower"].BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, -DynamicVars["DexterityPower"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		if (AmbushUpgradeGranted)
			return;
		AmbushUpgradeGranted = true;
		AmbushCount++;
	}
}
