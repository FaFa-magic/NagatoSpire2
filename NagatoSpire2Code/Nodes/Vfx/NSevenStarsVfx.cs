using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal partial class NSevenStarsVfx : Node2D
{
    internal const string StarShaderPath = "res://NagatoSpire2/shaders/vfx/seven_stars.gdshader";
    internal const string ThunderShaderPath = "res://NagatoSpire2/shaders/vfx/seven_stars_thunder.gdshader";
    private const string NodeName = "KamuiSevenStars";
    private static readonly Vector2[] Stars =
    [
        new(218, -505), new(191, -412), new(87, -425), new(66, -499),
        new(-28, -481), new(-119, -498), new(-201, -446)
    ];
    private readonly ShaderMaterial[] _stones = new ShaderMaterial[Stars.Length];
    private NagatoBoss _boss = null!;
    private NCombatRoom _room = null!;
    private Control? _flash;
    private ShaderMaterial _thunder = null!;
    private int _current = -1, _next = -1, _firing = -1;
    private float _time, _duration;

    private static NSevenStarsVfx? Find(NagatoBoss boss)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !boss.IsKamui || !boss.Creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant ||
            NCombatRoom.Instance is not { } room || room.GetCreatureNode(boss.Creature)?.Visuals is not { } visuals ||
            !visuals.IsNodeReady() || visuals.IsQueuedForDeletion())
            return null;

        if (visuals.GetNodeOrNull<NSevenStarsVfx>(NodeName) is { } existing)
            return existing.IsQueuedForDeletion() ? null : existing;

        var stars = new NSevenStarsVfx { Name = NodeName, _boss = boss, _room = room };
        visuals.AddChild(stars);
        visuals.MoveChild(stars, visuals.GetCurrentBody().GetIndex());
        return stars;
    }

    internal static void Show(NagatoBoss boss, int current, int next)
    {
        if (Find(boss) is not { } stars || (stars._current == current && stars._next == next))
            return;

        stars._current = current;
        stars._next = next;
        for (int i = 0; i < Stars.Length; i++)
            stars._stones[i].SetShaderParameter("rank", i == current ? 2 : i == next ? 1 : 0);
        stars.QueueRedraw();
    }

    internal static void Trigger(NagatoBoss boss, int index, bool extra)
    {
        if ((uint)index >= Stars.Length || Find(boss) is not { } stars)
            return;

        if (stars._firing >= 0)
            stars._stones[stars._firing].SetShaderParameter("release", 0f);
        stars._firing = index;
        stars._time = 0f;
        stars._duration = index == 6 ? .82f : extra ? .56f : .42f;
        if (SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast)
            stars._duration *= .65f;
        if (extra || index == 6)
            stars.Strike(index);
        else
            stars._flash?.Hide();
    }

    public override void _Ready()
    {
        var shader = ResourceLoader.Load<Shader>(StarShaderPath);
        for (int i = 0; i < Stars.Length; i++)
        {
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("phase", i * 1.12f);
            _stones[i] = material;
            AddChild(new ColorRect
            {
                Position = Stars[i] - new Vector2(48, 48),
                Size = new Vector2(96, 96),
                Material = material,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1f, .3);
    }

    public override void _Draw()
    {
        for (int i = 0; i < Stars.Length - 1; i++)
            ConnectStars(i, i + 1);
        ConnectStars(0, 3);
    }

    private void ConnectStars(int i, int j)
    {
        Vector2 a = Stars[i], b = Stars[j];
        Vector2 inset = (b - a).Normalized() * 15f;
        bool active = (i == _current && j == _next) || (j == _current && i == _next);
        DrawLine(a + inset, b - inset, new Color("241c47a8"), 3.6f, true);
        DrawLine(a + inset, b - inset, active ? new Color("ffdf9b") : new Color("c8c3f3a8"), 1.25f, true);
    }

    private void Strike(int index)
    {
        var layer = _room.CombatVfxContainer;
        if (layer.Size.X <= 0 || layer.Size.Y <= 0)
            return;
        if (_flash == null)
        {
            _flash = new Control { Name = "KamuiThunder", MouseFilter = Control.MouseFilterEnum.Ignore };
            layer.AddChild(_flash);
            _flash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _flash.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
            _thunder = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ThunderShaderPath) };
            var veil = new ColorRect { Material = _thunder, MouseFilter = Control.MouseFilterEnum.Ignore };
            _flash.AddChild(veil);
            veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        Vector2 source = layer.GetGlobalTransform().AffineInverse() * ToGlobal(Stars[index]);
        _thunder.SetShaderParameter("origin", source / layer.Size);
        _thunder.SetShaderParameter("judgment", index == 6);
        _thunder.SetShaderParameter("progress", 0f);
        _flash.Show();
    }

    public override void _Process(double delta)
    {
        if (!_boss.Creature.IsAlive || !_boss.IsKamui || CombatManager.Instance.IsOverOrEnding ||
            !ReferenceEquals(_room, NCombatRoom.Instance) || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant)
        {
            QueueFree();
            return;
        }
        if (_firing < 0)
            return;
        _time += (float)delta;
        float progress = Mathf.Min(1f, _time / _duration);
        _stones[_firing].SetShaderParameter("release", progress);
        if (_flash is { Visible: true })
            _thunder.SetShaderParameter("progress", progress);
        if (progress >= 1f)
        {
            _firing = -1;
            _flash?.Hide();
        }
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_flash) && !_flash!.IsQueuedForDeletion())
            _flash.QueueFree();
    }
}
