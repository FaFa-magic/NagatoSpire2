namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class BigShipsBigGunsDivineMight : SakuraBarrageRelicModel
{
	protected override int ShellsRequired => 2;

	protected override decimal LargeShellDamage => 5m;

	protected override decimal SmallShellDamage => 3m;
}
