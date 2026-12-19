using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public static class NagatoSoulbindingToriiVfx
{
    public const string ImpactSoundPath = "res://debug_audio/heavy_attack.mp3";
    public static IEnumerable<string> AssetPaths =>
        [NSoulbindingToriiVfx.ScenePath, NSoulbindingToriiVfx.TexturePath, ImpactSoundPath];

    public static async Task Play(Creature caster, int sealedCards)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive ||
            SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant ||
            CombatManager.Instance.IsOverOrEnding || !caster.IsAlive || NCombatRoom.Instance is not { } room)
            return;

        var targets = room.CreatureNodes.Where(node => node.Entity.Side == CombatSide.Enemy && node.Entity.IsHittable).ToArray();
        Rect2? Bounds()
        {
            Rect2? bounds = null;
            foreach (var node in targets)
            {
                if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree() || !node.Entity.IsHittable)
                    continue;
                var rect = node.Hitbox.GetGlobalRect();
                bounds = bounds?.Merge(rect) ?? rect;
            }
            return bounds;
        }

        if (Bounds() is not { } initial)
            return;

        static Vector2 Ground(Rect2 bounds) => new(bounds.GetCenter().X, bounds.End.Y + 6f);
        var vfx = PreloadManager.Cache.GetScene(NSoulbindingToriiVfx.ScenePath).Instantiate<NSoulbindingToriiVfx>();
        room.CombatVfxContainer.AddChild(vfx);
        vfx.IsCombatActive = () => !CombatManager.Instance.IsOverOrEnding && caster.IsAlive &&
            GodotObject.IsInstanceValid(room) && ReferenceEquals(NCombatRoom.Instance, room);
        vfx.TargetGroundPosition = () => Bounds() is { } bounds ? Ground(bounds) : null;
        vfx.Initialize(Ground(initial), initial.Size / vfx.GetGlobalTransform().Scale.Abs(), sealedCards,
            SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 1.6f : 1f);
        try
        {
            if (!await vfx.WaitForLandingAsync() || !GodotObject.IsInstanceValid(vfx) ||
                vfx.IsQueuedForDeletion() || !vfx.IsInsideTree() || vfx.IsCombatActive?.Invoke() != true)
                return;
            vfx.CommitImpact();
            NDebugAudioManager.Instance?.Play("heavy_attack.mp3");
            NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(vfx))
                vfx.Finish();
        }
    }
}
