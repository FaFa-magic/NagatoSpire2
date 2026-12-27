using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Screens;

public partial class NNagatoMemoryScreen : Control, IOverlayScreen
{
    private const string DirectoryPath = "res://NagatoSpire2/images/ui/memory/";
    private const string SkyPath = "res://NagatoSpire2/shaders/vfx/nagato_memory_sky.gdshader";
    private const string WakePath = "res://NagatoSpire2/shaders/vfx/nagato_memory_wake.gdshader";
    private const string BlossomPath = "res://NagatoSpire2/shaders/vfx/nagato_memory_blossoms.gdshader";
    private const float End = 2.56f;
    private static readonly Vector2 Design = new(1920, 1080);
    internal static IEnumerable<string> AssetPaths =>
    [
        DirectoryPath + "body.png", DirectoryPath + "lid.png", DirectoryPath + "palm.png",
        DirectoryPath + "sweep.png", DirectoryPath + "chronicle.png", SkyPath, WakePath, BlossomPath,
        .. NNagatoMemoryCard.AssetPaths, .. NagatoMemoryShards.AssetPaths
    ];

    private readonly TaskCompletionSource<int> _result = new();
    private readonly NNagatoMemoryCard[] _cards = new NNagatoMemoryCard[3];
    private Player _player = null!;
    private int _chapter;
    private Control _stage = null!;
    private ShaderMaterial _sky = null!, _wake = null!, _blossoms = null!;
    private Control _caption = null!;
    private Font _font = null!;
    private string _title = "", _quote = "";
    private float _age, _time, _rate;
    private int _chosen = -1;
    private bool _instant;

    public NetScreenType ScreenType => NetScreenType.CardSelection;
    public bool UseSharedBackstop => false;
    public Control? DefaultFocusedControl => _cards[1];

    internal static Task<int> ChooseAsync(Player player, int chapter)
    {
        if (NOverlayStack.Instance is not { } stack)
            return Task.FromResult(0);

        NPlayerHand.Instance?.CancelAllCardPlay();
        var screen = new NNagatoMemoryScreen { _player = player, _chapter = chapter };
        stack.Push(screen);
        return screen._result.Task;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var mode = SaveManager.Instance.PrefsSave.FastMode;
        _instant = mode == FastModeType.Instant;
        _rate = mode == FastModeType.Fast ? 1.8f : 1f;
        _age = _instant ? 1f : 0f;
        _font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        _title = NagatoMemoryEffects.Title(_chapter);
        _quote = NagatoMemoryEffects.Quote(_chapter);
        var atlas = PreloadManager.Cache.GetTexture2D(DirectoryPath + "chronicle.png");
        var background = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _stage = new Control { Size = Design, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_stage);
        _sky = AddLayer(SkyPath, 0);
        var (lacquer, silk) = _chapter switch
        {
            0 => (new Vector3(.32f, .063f, .12f), new Vector3(1, .41f, .26f)),
            1 => (new Vector3(.39f, .04f, .2f), new Vector3(1, .43f, .61f)),
            2 => (new Vector3(.055f, .13f, .31f), new Vector3(.52f, .76f, 1)),
            _ => (new Vector3(.18f, .11f, .3f), new Vector3(1, .79f, .75f))
        };
        _sky.SetShaderParameter("chapter", _chapter);
        _sky.SetShaderParameter("lacquer", lacquer);
        _sky.SetShaderParameter("silk", silk);
        _sky.SetShaderParameter("portrait", PreloadManager.Cache.GetTexture2D(DirectoryPath + "body.png"));
        _sky.SetShaderParameter("lashes", PreloadManager.Cache.GetTexture2D(DirectoryPath + "lid.png"));
        _sky.SetShaderParameter("palm", PreloadManager.Cache.GetTexture2D(DirectoryPath + "palm.png"));
        _wake = AddLayer(WakePath, 6);
        _wake.SetShaderParameter("sleeve", PreloadManager.Cache.GetTexture2D(DirectoryPath + "sweep.png"));
        _caption = new Control { Size = Design, MouseFilter = MouseFilterEnum.Ignore };
        _caption.Draw += DrawCaption;
        _stage.AddChild(_caption);
        for (int i = 0; i < 3; i++)
        {
            int option = i;
            var card = NNagatoMemoryCard.Create(_font, atlas, _chapter, i, NagatoMemoryEffects.Name(_chapter, i),
                NagatoMemoryEffects.Description(_player, _chapter, i));
            card.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(_ => Select(option)));
            _cards[i] = card;
            _stage.AddChild(card);
        }
        for (int i = 0; i < 3; i++)
        {
            _cards[i].FocusNeighborLeft = _cards[(i + 2) % 3].GetPath();
            _cards[i].FocusNeighborRight = _cards[(i + 1) % 3].GetPath();
        }
        _blossoms = CreateBlossoms(silk);
        Resized += Layout;
        Layout();
        RenderStage();
    }

    private ShaderMaterial AddLayer(string path, int z)
    {
        var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(path) };
        _stage.AddChild(new ColorRect
        {
            Size = Design, Material = material, ZIndex = z, MouseFilter = MouseFilterEnum.Ignore
        });
        return material;
    }

    private ShaderMaterial CreateBlossoms(Vector3 silk)
    {
        var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(BlossomPath) };
        material.SetShaderParameter("silk", silk);
        var petals = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
            Mesh = new QuadMesh { Size = Design },
            InstanceCount = 511,
            CustomAabb = new Aabb(0, 0, -1, Design.X, Design.Y, 2)
        };
        for (int i = 0; i < petals.InstanceCount; i++)
            petals.SetInstanceTransform2D(i, Transform2D.Identity);
        _stage.AddChild(new MultiMeshInstance2D { Multimesh = petals, Material = material, ZIndex = 4 });
        return material;
    }

    private void Layout()
    {
        _stage.Scale = Vector2.One * Mathf.Min(Size.X / Design.X, Size.Y / Design.Y);
        _stage.Position = (Size - Design * _stage.Scale) * .5f;
    }

    private void Select(int index)
    {
        if (_age < .69f || _chosen >= 0 || !IsVisibleInTree() ||
            !ReferenceEquals(ActiveScreenContext.Instance.GetCurrentScreen(), this))
            return;

        _chosen = index;
        _cards[index].Preserve();
        _blossoms.SetShaderParameter("slot", index);
        foreach (var card in _cards)
            card.MouseFilter = MouseFilterEnum.Ignore;
        _time = _instant ? End : 0;
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.Key1 and <= Key.Key3 } key ||
            !IsVisibleInTree() || !ReferenceEquals(ActiveScreenContext.Instance.GetCurrentScreen(), this))
            return;
        GetViewport().SetInputAsHandled();
        Select((int)(key.Keycode - Key.Key1));
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || _result.Task.IsCompleted)
            return;
        float step = Mathf.Min((float)delta, .05f) * _rate;
        _age += step;
        if (_chosen >= 0)
        {
            float previous = _time;
            _time += step;
            if (previous < .61f && _time >= .61f)
                SfxCmd.Play("event:/sfx/enemy/enemy_attacks/the_kin_minion/the_kin_minion_quick_slash", .28f);
            if (_time >= End)
            {
                NOverlayStack.Instance?.Remove(this);
                _result.TrySetResult(_chosen);
                return;
            }
        }
        RenderStage();
    }

    private void RenderStage()
    {
        Modulate = new Color(1, 1, 1, Ease(0, .12f, _age) * (1 - Ease(End - .33f, End, _time)));
        float sweep = Mathf.Lerp(1470f, 450f, Ease(.61f, 1.22f, _time));
        _sky.SetShaderParameter("age", _age);
        _sky.SetShaderParameter("decision", _time);
        _wake.SetShaderParameter("decision", _time);
        _wake.SetShaderParameter("tip_x", sweep);
        _caption.Modulate = new Color(1, 1, 1, Ease(.34f, .87f, _age) * (1 - Ease(.14f, .61f, _time)));
        _blossoms.SetShaderParameter("age", _age);
        _blossoms.SetShaderParameter("decision", _time);
        float spread = 1 - Mathf.Pow(1 - Mathf.Min(1, 2 * _age), 3);
        float light = 1 - Mathf.Pow(1 - Mathf.Min(1, _age), 3);
        for (int i = 0; i < 3; i++)
        {
            var card = _cards[i];
            if (!card.Visible)
                continue;
            var center = new Vector2(960 + 350 * (i - 1) * spread, 706);
            float size = .8f + .2f * card.Lift;
            float tint = light;
            if (i == _chosen)
            {
                float settle = Ease(1.14f, 1.94f, _time);
                float arc = Mathf.Sin(settle * Mathf.Pi);
                center = center.Lerp(new Vector2(960, 699), settle) + new Vector2((i - 1) * 12, -44) * arc;
                card.Rotation = (1 - i) * .063f * arc;
                _blossoms.SetShaderParameter("heart", center);
                size = Mathf.Lerp(size, .76f, Ease(0, .6f, _time)) + .108f * arc + .084f * settle - .18f * Ease(2.17f, End, _time);
                tint = 1 + .23f * Mathf.Sin(Ease(.68f, 1.64f, _time) * Mathf.Pi);
            }
            else if (_chosen >= 0)
            {
                size = Mathf.Lerp(size, .8f, Ease(0, .28f, _time));
                tint = 1 - .45f * Ease(0, .30f, _time);
                if (sweep <= center.X + 120)
                {
                    NagatoMemoryShards.Burst(_stage, card.Face, center, new Vector2(328, 440) * size, _rate);
                    card.Hide();
                    SfxCmd.Play("event:/sfx/block_break", .52f);
                    continue;
                }
            }
            card.Illuminate(_age, _time);
            card.Modulate = new Color(tint, tint, tint, Ease(0, .19f, _age));
            card.Position = center - card.PivotOffset;
            card.Scale = Vector2.One * size;
        }
    }

    private static float Ease(float from, float to, float t) => Mathf.SmoothStep(from, to, t);

    private void DrawCaption()
    {
        var gold = new Color("f1d9a7");
        float span = _font.GetStringSize(_title, fontSize: 26).X * .5f + 27;
        foreach (int side in new[] { -1, 1 })
        {
            var p = new Vector2(960 + side * span, 937);
            _caption.DrawSetTransform(p, Mathf.Pi * .25f);
            _caption.DrawRect(new Rect2(-3, -3, 6, 6), gold);
            _caption.DrawSetTransform(Vector2.Zero);
            var near = p + new Vector2(side * 11, 0);
            var far = p + new Vector2(side * 183, 0);
            _caption.DrawPolygon([near, near + Vector2.Down * 1.5f, far + Vector2.Down * 1.5f, far],
                [gold, gold, Colors.Transparent, Colors.Transparent]);
        }
        _caption.DrawString(_font, new Vector2(0, 946), _title, HorizontalAlignment.Center, 1920, 26, gold);
        _caption.DrawString(_font, new Vector2(100, 1005), _quote, HorizontalAlignment.Center, 1720, 29, new Color("e2e4e6"));
    }

    public void AfterOverlayOpened()
    {
        if (!_instant)
            SfxCmd.Play("event:/sfx/ui/enchant_shimmer", .62f);
    }
    public void AfterOverlayShown() => Show();
    public void AfterOverlayHidden() => Hide();
    public void AfterOverlayClosed() => QueueFree();
    public override void _ExitTree() => _result.TrySetResult(Math.Max(0, _chosen));
}
