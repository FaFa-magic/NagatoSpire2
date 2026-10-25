using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Orbs;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class SwiftAsWind() : NagatoAmbushCardModel(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), IModelCapabilitySource
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Retain];

	public void BuildDefaultCapabilities(ModelCapabilityList capabilities) =>
		capabilities.Add<CardOrbCapability>().SetOrbs(ModelDb.Orb<WindOrb>().ToMutable(), ModelDb.Orb<WindOrb>().ToMutable());

	protected override Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		NagatoCardOrbs.Bind(choiceContext, this, ModelDb.Orb<WindOrb>().ToMutable());

	protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Retain);
}
