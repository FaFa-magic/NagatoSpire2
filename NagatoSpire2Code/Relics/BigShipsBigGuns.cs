using MegaCrit.Sts2.Core.Combat;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

[RegisterCharacterStarterRelic(typeof(NagatoCharacter))]
[RegisterTouchOfOrobasRefinement(typeof(BigShipsBigGunsDivineMight))]
public sealed class BigShipsBigGuns : SakuraBarrageRelicModel
{
	public override bool ShowCounter => CombatManager.Instance.IsInProgress;
	public override int DisplayAmount => IsMutable && ShowCounter ? ShellsPlayed : 0;

	protected override int ShellsRequired => 3;

	protected override decimal LargeShellDamage => 2m;

	protected override decimal SmallShellDamage => 1m;
}
