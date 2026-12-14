using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public static class NagatoKamuiStormVfx
{
    private const string FrontNodeName = "NagatoKamuiStorm";
    private const string BackNodeName = "NagatoKamuiStormBack";

    public static NNagatoKamuiStormVfx? Ensure(NagatoBoss boss, bool instantFull = false)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !boss.IsKamui || !boss.Creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding || NCombatRoom.Instance is not { } room)
            return null;

        var existing = room.CombatVfxContainer.GetNodeOrNull<NNagatoKamuiStormVfx>(FrontNodeName);
        if (existing is not null && !existing.IsQueuedForDeletion())
        {
            if (instantFull)
                existing.SnapToFullStorm();
            return existing;
        }
        if (existing is not null)
            existing.Name = FrontNodeName + "_expired";

        if (room.BackCombatVfxContainer.GetNodeOrNull<Node>(BackNodeName) is { } oldBack)
        {
            oldBack.Name = BackNodeName + "_expired";
            oldBack.QueueFree();
        }

        var backLayer = new Control
        {
            Name = BackNodeName,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        backLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        room.BackCombatVfxContainer.AddChild(backLayer);
        room.BackCombatVfxContainer.MoveChild(backLayer, 0);

        var storm = new NNagatoKamuiStormVfx { Name = FrontNodeName };
        storm.Configure(
            backLayer,
            isStormActive: () => boss.IsKamui && boss.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding &&
                GodotObject.IsInstanceValid(room) && room.IsInsideTree() && ReferenceEquals(NCombatRoom.Instance, room),
            onLightningRimChanged: rim => boss.SetKamuiLightningRim(rim),
            startInstantFull: instantFull);

        // Front storm sits in CombatVfxContainer (above creatures, below cards/top bar);
        // Back storm sits in BackCombatVfxContainer (behind creatures, lighting sky & pond ripples).
        room.CombatVfxContainer.AddChild(storm);
        room.CombatVfxContainer.MoveChild(storm, 0);
        return storm;
    }
}
