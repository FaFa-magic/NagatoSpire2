using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

[RegisterCharacterStarterRelic(typeof(NagatoCharacter))]
[RegisterTouchOfOrobasRefinement(typeof(BigShipsBigGunsDivineMight))]
public sealed class BigShipsBigGuns : SakuraBarrageRelicModel
{
	protected override int ShellsRequired => 2;

	protected override decimal LargeShellDamage => 2m;

	protected override decimal SmallShellDamage => 1m;
}
