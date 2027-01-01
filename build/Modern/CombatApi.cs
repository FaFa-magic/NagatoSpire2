using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.ModernPatches;
using STS2RitsuLib.Patching.Core;

namespace NagatoSpire2.NagatoSpire2Code;

internal sealed partial class ModernApi : GameApi
{
    internal override void RegisterCombat(ModPatcher patcher)
    {
        patcher.RegisterPatch<ToriiDamagePatch>();
        patcher.RegisterPatch<LunarCycleDamagePatch>();
        patcher.RegisterPatch<ShrineDeathPatch>();
    }

    internal override AbstractModel? MultiplayerScaling(ICombatState combat) =>
        combat.RunModels.OfType<MultiplayerScalingModel>().FirstOrDefault();

    internal override int? IntendedHpLoss(DamageResult result) => result.IntendedHpLoss;
    internal override bool IsDread(GameMode mode) => mode == GameMode.Dread;
}
