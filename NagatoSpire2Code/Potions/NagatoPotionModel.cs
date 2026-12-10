using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Potions;

[RegisterPotion(typeof(NagatoPotionPool), Inherit = true)]
public abstract class NagatoPotionModel : ModPotionTemplate
{
	public override PotionUsage Usage => PotionUsage.CombatOnly;
	public override TargetType TargetType => TargetType.AnyPlayer;

	public override PotionAssetProfile AssetProfile => new(
		ImagePath: $"res://NagatoSpire2/images/potions/big/{GetType().Name}.png",
		OutlinePath: $"res://NagatoSpire2/images/potions/outline/{GetType().Name}.png");
}
