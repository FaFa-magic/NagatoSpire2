using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Content;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Keywords;

[RegisterOwnedCardKeyword(nameof(Choice), CardDescriptionPlacement = ModKeywordCardDescriptionPlacement.None)]
[RegisterOwnedCardKeyword(nameof(Ambush))]
[RegisterOwnedCardKeyword(nameof(Readiness), CardDescriptionPlacement = ModKeywordCardDescriptionPlacement.BeforeCardDescription)]
public sealed class NagatoKeywords
{
	public static readonly CardKeyword Ambush = ModContentRegistry.GetQualifiedKeywordId(MainFile.ModId, nameof(Ambush)).GetModCardKeyword();
	public static readonly CardKeyword Choice = ModContentRegistry.GetQualifiedKeywordId(MainFile.ModId, nameof(Choice)).GetModCardKeyword();
	public static readonly CardKeyword Readiness = ModContentRegistry.GetQualifiedKeywordId(MainFile.ModId, nameof(Readiness)).GetModCardKeyword();
}
