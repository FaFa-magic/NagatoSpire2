using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public static class NagatoKamuiStormVfx
{
    private const string NodeName = "NagatoKamuiStorm";

    public static void Ensure(NagatoBoss boss)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !boss.IsKamui || !boss.Creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding || NCombatRoom.Instance is not { } room)
            return;
        var existing = room.CombatVfxContainer.GetNodeOrNull<NNagatoKamuiStormVfx>(NodeName);
        if (existing is not null && !existing.IsQueuedForDeletion())
            return;
        if (existing is not null)
            existing.Name = NodeName + "_expired";
        var storm = new NNagatoKamuiStormVfx { Name = NodeName };
        storm.IsStormActive = () => boss.IsKamui && boss.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding &&
            GodotObject.IsInstanceValid(room) && room.IsInsideTree() && ReferenceEquals(NCombatRoom.Instance, room);
        // Official CombatVfxContainer is above creatures and below cards/top bar.
        // Removing this room also removes all weather; no persistent global state.
        room.CombatVfxContainer.AddChild(storm);
        room.CombatVfxContainer.MoveChild(storm, 0);
    }
}
