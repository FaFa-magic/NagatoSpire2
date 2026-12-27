using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Encounters;

namespace NagatoSpire2.NagatoSpire2Code.Badges;

public sealed class NagatoKamuiVictoryBadge : NagatoVictoryBadge<NagatoBossEncounter>
{
    public const string BadgeId = "NAGATO_SPIRE2_BADGE_NAGATO_KAMUI";
    public const string IconPath = "res://NagatoSpire2/images/ui/badges/nagato_kamui.png";
    public override string Id => BadgeId;
    public override string CustomBadgeIconPath => IconPath;
    public override BadgeRarity Rarity(SerializableRun run, SerializablePlayer player) => BadgeRarity.Gold;
}
