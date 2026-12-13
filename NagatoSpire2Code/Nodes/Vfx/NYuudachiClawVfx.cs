using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NYuudachiClawVfx : Node2D
{
    private const string ClawPath = "res://NagatoSpire2/images/vfx/yuudachi_meta/claw.png";
    private const string SparksPath = "res://NagatoSpire2/images/vfx/yuudachi_meta/sparks.png";
    private const float Duration = 0.32f;
    private Texture2D _claw = null!;
    private Texture2D _sparks = null!;
    private float _age;

    public static IEnumerable<string> AssetPaths => [ClawPath, SparksPath];

    public static NYuudachiClawVfx? Create(Creature target, int hit)
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
            return null;

        return new NYuudachiClawVfx
        {
            GlobalPosition = node.VfxSpawnPosition,
            Rotation = (hit % 3) switch { 0 => -0.64f, 1 => 0.66f, _ => -0.12f },
            _claw = PreloadManager.Cache.GetTexture2D(ClawPath),
            _sparks = PreloadManager.Cache.GetTexture2D(SparksPath)
        };
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= Duration)
            QueueFree();
        else
            QueueRedraw();
    }

    public override void _Draw()
    {
        float t = _age / Duration;
        float sweep = 1f - Mathf.Pow(1f - Mathf.Min(t * 3f, 1f), 3f);
        float fade = 1f - t;
        for (int i = -1; i <= 1; i++)
        {
            float width = (i == 0 ? 360f : 290f) * (0.25f + 0.75f * sweep);
            float height = 76f * fade;
            DrawTextureRect(_claw, new Rect2(150f - width, 25f * i - height * 0.5f, width, height),
                false, new Color(1f, 1f, 1f, fade));
        }

        int frame = (int)(t * 8);
        var source = new Rect2(frame % 4 * 128, frame / 4 * 256, 128, 256);
        for (int i = -1; i <= 1; i++)
        {
            DrawSetTransform(new Vector2(i * (48f + 80f * t), i == 0 ? -60f * t : 40f * t), i * 0.65f);
            DrawTextureRectRegion(_sparks, new Rect2(-40, -80, 80, 160), source);
        }
    }
}
