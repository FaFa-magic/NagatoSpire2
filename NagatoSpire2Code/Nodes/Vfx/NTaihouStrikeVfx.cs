using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NTaihouStrikeVfx : Node2D
{
    private const string BloomPath = "res://NagatoSpire2/images/vfx/taihou_meta/bloom.png";
    private const string FlowersPath = "res://NagatoSpire2/images/vfx/taihou_meta/flowers.png";
    private Texture2D _bloom = null!;
    private Texture2D _flowers = null!;
    private Vector2[] _destinations = [];
    private float _duration;
    private float _age;

    public static IEnumerable<string> AssetPaths => [BloomPath, FlowersPath];

    public static NTaihouStrikeVfx? Launch(Creature source, float duration)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room ||
            room.GetCreatureNode(source) is not { } attacker || source.CombatState is not { } combat)
            return null;

        var start = attacker.VfxSpawnPosition;
        return new NTaihouStrikeVfx
        {
            GlobalPosition = start,
            _duration = duration,
            _destinations = combat.PlayerCreatures.Where(c => c.IsAlive)
                .Select(c => room.GetCreatureNode(c)).OfType<NCreature>()
                .Select(node => node.VfxSpawnPosition - start).ToArray()
        };
    }

    public static void Blossom(Creature target) =>
        target.GetVfxContainer()?.AddChildSafely(Impact(target, 1.4f));

    public static NTaihouStrikeVfx? Impact(Creature target, float scale)
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
            return null;

        return new NTaihouStrikeVfx
        {
            GlobalPosition = node.VfxSpawnPosition,
            Scale = Vector2.One * scale,
            _duration = 0.45f,
            _bloom = PreloadManager.Cache.GetTexture2D(BloomPath),
            _flowers = PreloadManager.Cache.GetTexture2D(FlowersPath)
        };
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _duration)
            QueueFree();
        else
            QueueRedraw();
    }

    public override void _Draw()
    {
        float t = Mathf.Clamp(_age / _duration, 0f, 1f);
        if (_bloom == null)
        {
            foreach (var end in _destinations)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 Point(float u) => end * u + Vector2.Up * ((85f + 48f * i) * Mathf.Sin(Mathf.Pi * u));
                    Vector2 head = Point(t);
                    Vector2 tail = Point(Mathf.Max(t - 0.12f, 0f));
                    DrawLine(tail, head, new Color(1f, 0.06f, 0.22f, 0.5f), 9f, true);
                    DrawLine(tail.Lerp(head, 0.25f), head, new Color(1f, 0.72f, 0.52f), 3f, true);
                    DrawCircle(head, 4f, Colors.White);
                }
            }
            return;
        }

        int frame = Mathf.Min(3, (int)(t * 5));
        var color = new Color(1f, 1f, 1f, 1f - t * t);
        float radius = 78f + 72f * t;
        DrawTextureRectRegion(_bloom, new Rect2(-radius, -radius, radius * 2, radius * 2), Tile(frame), color);
        for (int i = 0; i < 7; i++)
        {
            float angle = i * Mathf.Tau / 7 + t * 0.45f;
            Vector2 offset = Vector2.FromAngle(angle) * (30f + 120f * t) + Vector2.Down * (45f * t * t);
            DrawSetTransform(offset, angle + t * 2);
            DrawTextureRectRegion(_flowers, new Rect2(-24, -24, 48, 48), Tile(i % 4), color);
        }
    }

    private static Rect2 Tile(int index) => new(index % 2 * 128, index / 2 * 128, 128, 128);
}
