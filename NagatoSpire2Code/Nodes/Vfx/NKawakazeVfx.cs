using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
#if STS2_111
using MegaCrit.Sts2.Core.Nodes.Combat;
#endif
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NKawakazeVfx : Node2D
{
    private static readonly Color Frost = new("9cffff");
    private static readonly Color Violet = new("9851ff");
    private const string MistPath = "res://NagatoSpire2/images/vfx/sakura_barrage/smoke.png";
    private const string LightPath = "res://NagatoSpire2/images/vfx/sakura_barrage/glow.png";
    public static IEnumerable<string> AssetPaths => [MistPath, LightPath];

    private const int Samples = 27;
    private static readonly float[] Taper = Enumerable.Range(0, Samples)
        .Select(i => Mathf.Sin(Mathf.Pi * i / (Samples - 1))).ToArray();
    private readonly Vector2[] _arc = new Vector2[Samples];
    private readonly Color[] _ink = new Color[Samples];
    private bool _smoke;
    private Texture2D _texture = null!;
    private float _age;

    public override void _Ready() => _texture = PreloadManager.Cache.GetTexture2D(_smoke ? MistPath : LightPath);

    public static NKawakazeVfx? Slash(Creature target, bool heavy, int hit)
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
            return null;

        return new NKawakazeVfx
        {
            GlobalPosition = node.VfxSpawnPosition,
            Rotation = heavy ? -0.35f : hit == 0 ? 0.79f : -0.79f,
            Scale = new Vector2(hit == 0 ? 1 : -1, 1) * (heavy ? 1.16f : 0.85f)
        };
    }

    public static void Smoke(Creature source)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room || room.GetCreatureNode(source) is not { } node)
            return;

        room.CombatVfxContainer.AddChildSafely(new NKawakazeVfx
        {
            GlobalPosition = node.VfxSpawnPosition,
            _smoke = true
        });
    }

    public static async Task Retreat(Creature source)
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.GetCreatureNode(source) is not { } node ||
            SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant)
            return;

#if STS2_111
        var display = node.GetNode<NCreatureStateDisplay>("%HealthBar");
        bool visible = display.Visible;
        node.ToggleIsInteractable(false);
        display.Visible = visible;
        display.AnimateOut();
#else
        node.SetIsInteractable(false, false);
        node.AnimateOutStateDisplay();
#endif
        node.SetAnimationTrigger("Flee");
        Smoke(source);
        double duration = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 0.28 : 0.56;
        var tween = node.CreateTween();
        tween.TweenProperty(node.Body, "position", node.Body.Position + new Vector2(860, -55), duration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(node.Body, "self_modulate:a", 0f, duration * 0.65).SetDelay(duration * 0.35);
        await tween.AwaitFinished(node);
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= (_smoke ? 0.85f : 0.38f))
            QueueFree();
        else
            QueueRedraw();
    }

    public override void _Draw()
    {
        if (_smoke)
        {
            DrawMist(_age / 0.85f);
            return;
        }

        float t = _age / 0.38f;
        float fade = 1f - t * t;
        float head = Mathf.Min(1f, 0.42f + 3.6f * t);
        float tail = Mathf.Max(0, 1.5f * t - 0.53f);
        for (int i = 0; i < _arc.Length; i++)
        {
            float u = i / (float)(_arc.Length - 1);
            float x = 1 - 2 * Mathf.Lerp(tail, head, u);
            _arc[i] = new Vector2(255 * x, 68 * x * x - 34 * t);
        }

        Stroke(new Color("220c40"), 35 * fade, 0.82f * fade);
        Stroke(Violet, 24 * fade, 0.78f * fade);
        Stroke(Frost, 12 * fade, 0.93f * fade);
        Stroke(Colors.White, 5 * fade, fade);
        float flash = (1 - t) * (1 - t);
        DrawTextureRect(_texture, new Rect2(-185, -105, 370, 210), false, Frost with { A = flash });
        DrawLine(Vector2.Up * 105 * flash, Vector2.Down * 105 * flash, Colors.White with { A = flash }, 4, true);
        DrawLine(Vector2.Left * 195 * flash, Vector2.Right * 195 * flash, Colors.White with { A = flash }, 2, true);
        for (int i = 0; i < 19; i++)
        {
            var direction = Vector2.FromAngle(i * 2.4f);
            var tip = direction * ((1 - flash) * (95 + i * 6) + 12);
            var color = i % 2 == 0 ? Frost : new Color("ff85af");
            DrawLine(tip, tip + direction * (10 + i * 1.8f) * fade, color with { A = fade }, 2.8f * fade, true);
        }
    }

    private void Stroke(Color color, float width, float opacity)
    {
        for (int i = 0; i < _ink.Length; i++)
            _ink[i] = color with { A = Taper[i] * opacity };
        DrawPolylineColors(_arc, _ink, width, true);
    }

    private void DrawMist(float t)
    {
        float fade = Mathf.Sin(Mathf.Pi * t);
        var rect = new Rect2(-1, -1, 2, 2);
        for (int i = 0; i < 18; i++)
        {
            float angle = i * 2.4f + t * (i % 2 == 0 ? 1.45f : -0.85f);
            var direction = Vector2.FromAngle(angle);
            var center = direction * (36 + 145 * t + i * 3) + Vector2.Up * (180 * t - 105);
            float radius = (98 + i * 4) * (0.65f + t);
            DrawSetTransform(center + direction * 25, angle, new Vector2(radius, radius * 1.45f));
            DrawTextureRect(_texture, rect, false, (i % 3 == 0 ? Violet : Frost) with { A = 0.85f * fade });
            DrawSetTransform(center, angle + 0.5f * t, new Vector2(radius, radius * 1.35f));
            DrawTextureRect(_texture, rect, false, new Color(0.07f, 0.08f, 0.21f, fade));
            DrawSetTransform(Vector2.Zero);
            if (i % 3 == 0)
                DrawArc(center, radius * 0.64f, angle - 0.3f, angle + 1.25f, 18, Frost with { A = fade * 0.45f }, 2, true);
        }
    }
}
