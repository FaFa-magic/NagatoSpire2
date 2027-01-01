using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Core;

namespace NagatoSpire2.NagatoSpire2Code;

internal partial class GameApi
{
    internal virtual void RegisterCombat(ModPatcher patcher) { }
    internal virtual AbstractModel? MultiplayerScaling(ICombatState combat) => combat.MultiplayerScalingModel;
    internal virtual int? IntendedHpLoss(DamageResult result) => null;
    internal virtual bool IsDread(GameMode mode) => false;
}
