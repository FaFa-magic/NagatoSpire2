using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Two-depth atmospheric tempest director for Nagato Phase 2 ("神威"):
/// - Back layer (BackCombatVfxContainer): rolling storm clouds, distant rain curtain, pond splash ripples,
///   sheet-lightning cloud glow, and recursive jagged forked lightning bolts BEHIND combatants.
/// - Front layer (CombatVfxContainer): dark tempest color-grade & vignette, wind-gusting mid/near rain,
///   pond floor spray mist, wind-whipped charred sakura petals, thunder audio & subtle micro-tremor.
/// Pure client-side visual presentation; never touches combat RNG or gameplay state.
/// </summary>
[GlobalClass]
public partial class NNagatoKamuiStormVfx : Control
{
    public const string ShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_kamui_storm.gdshader";
    public const string BackdropShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_storm_backdrop.gdshader";
    private const string PetalTexturePath = "res://NagatoSpire2/images/vfx/sakura.png";
    private const string ThunderCrackSfx = "event:/sfx/characters/defect/defect_lightning_evoke";
    private const string DistantThunderSfx = "event:/sfx/characters/defect/defect_lightning_channel";

    public const float FadeInDuration = 1.15f;
    public const float FadeOutDuration = 0.85f;
    public const float FlashRiseDuration = 0.018f;
    public const float FlashHoldUntil = 0.24f;
    public const float FlashDuration = 1.55f;
    public const float SkyFlashDuration = 0.44f;

    private readonly RandomNumberGenerator _cosmeticRng = new();
    private ShaderMaterial _frontMaterial = null!;
    private ShaderMaterial? _backMaterial;
    private Control? _backLayer;
    private Node2D? _skyBolts;
    private CpuParticles2D? _windPetals;

    private Func<bool>? _isStormActive;
    private Action<float>? _onLightningRimChanged;
    private Vector2 _lightOrigin = new(0.20f, 0.16f);
    private Vector2 _strikeCanvasSize = new(1920f, 1080f);
    private bool _hasForkedBolt;
    private float _cloudSeed;
    private float _age;
    private float _strength;
    private float _nextStrike = 3.2f;
    private float _strikeAge = -1f;
    private bool _ending;
    private bool _startInstantFull;

    public void Configure(
        Control backLayer,
        Func<bool> isStormActive,
        Action<float>? onLightningRimChanged,
        bool startInstantFull)
    {
        _backLayer = backLayer;
        _isStormActive = isStormActive;
        _onLightningRimChanged = onLightningRimChanged;
        _startInstantFull = startInstantFull;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 0;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _cosmeticRng.Randomize();

        // 1. Build Back Storm Layer inside BackCombatVfxContainer (BEHIND Nagato & Players)
        if (GodotObject.IsInstanceValid(_backLayer))
        {
            _backMaterial = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(BackdropShaderPath) };
            var backRect = new ColorRect
            {
                Name = "StormBackdrop",
                MouseFilter = MouseFilterEnum.Ignore,
                Material = _backMaterial
            };
            backRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _backLayer!.AddChild(backRect);

            _skyBolts = new Node2D
            {
                Name = "ForkedLightning",
                Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
            };
            _backLayer.AddChild(_skyBolts);
        }

        // 2. Build Front Storm Veil & Multi-Depth Rain inside CombatVfxContainer
        _frontMaterial = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
        var veil = new ColorRect
        {
            Name = "StormVeil",
            MouseFilter = MouseFilterEnum.Ignore,
            Material = _frontMaterial
        };
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(veil);

        // 3. Wind-whipped charred sakura petals driven diagonally across the storm
        if (ResourceLoader.Exists(PetalTexturePath))
        {
            var petalRamp = new Gradient();
            petalRamp.Offsets = [0f, 0.2f, 0.78f, 1f];
            petalRamp.Colors =
            [
                new Color(0.55f, 0.16f, 0.26f, 0f),
                new Color(0.76f, 0.24f, 0.36f, 0.68f),
                new Color(0.18f, 0.10f, 0.18f, 0.56f),
                new Color(0.08f, 0.08f, 0.14f, 0f)
            ];
            _windPetals = new CpuParticles2D
            {
                Name = "StormCharredPetals",
                Position = new Vector2(1150f, -40f),
                Amount = 22,
                Texture = ResourceLoader.Load<Texture2D>(PetalTexturePath),
                Lifetime = 3.2f,
                Preprocess = 1.5f,
                EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
                EmissionRectExtents = new Vector2(1250f, 80f),
                Direction = new Vector2(-0.52f, 0.85f),
                Spread = 16f,
                Gravity = new Vector2(-180f, 160f),
                InitialVelocityMin = 420f,
                InitialVelocityMax = 680f,
                AngularVelocityMin = -320f,
                AngularVelocityMax = 320f,
                ScaleAmountMin = 0.24f,
                ScaleAmountMax = 0.52f,
                ColorRamp = petalRamp
            };
            AddChild(_windPetals);
        }

        if (_startInstantFull)
            _strength = 1f;

        UpdateMaterials(0f);
    }

    public void SnapToFullStorm()
    {
        _ending = false;
        _strength = 1f;
        UpdateMaterials(FlashEnvelope(_strikeAge));
    }

    public void FadeOut()
    {
        _ending = true;
        if (GodotObject.IsInstanceValid(_windPetals))
            _windPetals!.Emitting = false;
    }

    public void TriggerImmediateStrike(bool dramaticFork = true, bool playAudio = true, bool microShake = true)
    {
        if (_ending)
            return;
        BeginStrike(forceFork: dramaticFork, playAudio: playAudio, microShake: microShake);
        _nextStrike = _cosmeticRng.RandfRange(6.2f, 10.5f);
    }

    public override void _ExitTree()
    {
        _onLightningRimChanged?.Invoke(0f);
        if (GodotObject.IsInstanceValid(_backLayer) && !_backLayer!.IsQueuedForDeletion())
            _backLayer.QueueFree();
    }

    public override void _Process(double delta)
    {
        if (_isStormActive?.Invoke() == false)
            FadeOut();

        float dt = (float)delta;
        _age += dt;
        _strength = Mathf.MoveToward(_strength, _ending ? 0f : 1f,
            dt / (_ending ? FadeOutDuration : FadeInDuration));

        if (_ending && _strength <= 0f)
        {
            QueueFree();
            return;
        }

        if (_strikeAge >= 0f)
        {
            _strikeAge += dt;
            if (_strikeAge >= FlashDuration)
                _strikeAge = -1f;
        }

        if (!_ending && _strength > 0.7f)
        {
            _nextStrike -= dt;
            if (_nextStrike <= 0f)
            {
                bool forked = _cosmeticRng.Randf() < 0.52f;
                BeginStrike(forceFork: forked, playAudio: true, microShake: forked);
                _nextStrike = _cosmeticRng.RandfRange(5.8f, 10.2f);
            }
        }

        UpdateMaterials(FlashEnvelope(_strikeAge));
    }

    /// <summary>Sharp double-crest thunder flash: crisp initial crack + secondary cloud re-flash + moody decay.</summary>
    public static float FlashEnvelope(float age)
    {
        if (age < 0f || age >= FlashDuration)
            return 0f;
        if (age < FlashRiseDuration)
            return Mathf.SmoothStep(0f, 1f, age / FlashRiseDuration);
        if (age <= FlashHoldUntil)
        {
            // Subtle twin-flicker heartbeat typical of real cloud-to-ground lightning
            float dip = 1f - 0.24f * Mathf.Sin((age - FlashRiseDuration) / (FlashHoldUntil - FlashRiseDuration) * Mathf.Pi);
            return dip;
        }
        return 1f - Mathf.SmoothStep(0f, 1f, (age - FlashHoldUntil) / (FlashDuration - FlashHoldUntil));
    }

    public static float SkyFlashEnvelope(float age)
    {
        if (age < 0f || age >= SkyFlashDuration)
            return 0f;
        float attack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(age / FlashRiseDuration, 0f, 1f));
        float decay = Mathf.Exp(-Math.Max(0f, age - FlashRiseDuration) * 7.2f);
        float reflash = Mathf.Exp(-Mathf.Pow((age - 0.13f) / 0.032f, 2f)) * 0.58f;
        float tail = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((age - 0.26f) / (SkyFlashDuration - 0.26f), 0f, 1f));
        return Mathf.Clamp((attack * decay + reflash) * tail, 0f, 1f);
    }

    private void BeginStrike(bool forceFork, bool playAudio, bool microShake)
    {
        _strikeAge = 0f;
        _hasForkedBolt = forceFork;

        float x = _cosmeticRng.Randf() < 0.5f
            ? _cosmeticRng.RandfRange(0.11f, 0.24f)
            : _cosmeticRng.RandfRange(0.75f, 0.89f);
        _lightOrigin = new Vector2(x, _cosmeticRng.RandfRange(0.10f, 0.19f));
        _cloudSeed = _cosmeticRng.RandfRange(0f, 100f);

        if (playAudio)
            SfxCmd.Play(forceFork ? ThunderCrackSfx : DistantThunderSfx);
        if (microShake && forceFork)
            NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);

        if (!GodotObject.IsInstanceValid(_skyBolts))
            return;

        foreach (Node child in _skyBolts!.GetChildren())
            child.QueueFree();

        Vector2 canvas = Size.X > 1f && Size.Y > 1f ? Size : new Vector2(1920f, 1080f);
        _strikeCanvasSize = canvas;

        if (!_hasForkedBolt)
            return;

        // Build jagged midpoint-displaced main lightning bolt tearing down behind the Sacred Sakura
        Vector2 top = new(x * canvas.X, canvas.Y * 0.01f);
        Vector2 bottom = new((x + _cosmeticRng.RandfRange(-0.07f, 0.07f)) * canvas.X, canvas.Y * _cosmeticRng.RandfRange(0.44f, 0.56f));
        Vector2[] mainPts = BuildJaggedBolt(top, bottom, generations: 4, jitter: 52f);
        AddTriplePassBolt(mainPts, 1.0f);

        // Add 2–3 dramatic branching secondary forks
        int branchCount = _cosmeticRng.RandiRange(2, 3);
        for (int b = 0; b < branchCount; b++)
        {
            int anchorIdx = Math.Clamp(3 + b * 4, 2, mainPts.Length - 3);
            Vector2 start = mainPts[anchorIdx];
            float dir = (b % 2 == 0 ? 1f : -1f) * _cosmeticRng.RandfRange(0.65f, 1.15f);
            Vector2 end = start + new Vector2(dir * _cosmeticRng.RandfRange(95f, 185f), _cosmeticRng.RandfRange(85f, 165f));
            Vector2[] branchPts = BuildJaggedBolt(start, end, generations: 3, jitter: 24f);
            AddTriplePassBolt(branchPts, 0.52f);
        }
    }

    private Vector2[] BuildJaggedBolt(Vector2 a, Vector2 b, int generations, float jitter)
    {
        var pts = new List<Vector2> { a, b };
        float disp = jitter;
        for (int g = 0; g < generations; g++)
        {
            var next = new List<Vector2>(pts.Count * 2 - 1);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 p0 = pts[i];
                Vector2 p1 = pts[i + 1];
                Vector2 mid = (p0 + p1) * 0.5f;
                Vector2 perp = (p1 - p0).Normalized().Orthogonal();
                mid += perp * _cosmeticRng.RandfRange(-disp, disp);
                next.Add(p0);
                next.Add(mid);
            }
            next.Add(pts[^1]);
            pts = next;
            disp *= 0.54f;
        }
        return pts.ToArray();
    }

    private void AddTriplePassBolt(Vector2[] points, float weight)
    {
        var taper = new Curve();
        taper.AddPoint(new Vector2(0f, 1f));
        taper.AddPoint(new Vector2(0.55f, 0.72f));
        taper.AddPoint(new Vector2(1f, 0.08f));

        (float width, Color color)[] passes =
        [
            (22f * weight, new Color(0.45f, 0.68f, 1f, 0.22f * weight)),
            (8.5f * weight, new Color(0.72f, 0.86f, 1f, 0.55f * weight)),
            (2.4f * weight, new Color(0.97f, 0.99f, 1f, 0.98f * weight))
        ];

        foreach (var (width, color) in passes)
        {
            _skyBolts!.AddChild(new Line2D
            {
                Points = points,
                Width = width,
                WidthCurve = taper,
                DefaultColor = color,
                UseParentMaterial = true,
                Antialiased = true,
                JointMode = Line2D.LineJointMode.Round,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round
            });
        }
    }

    private void UpdateMaterials(float flash)
    {
        Vector2 canvas = Size.X > 1f && Size.Y > 1f ? Size : new Vector2(1920f, 1080f);
        float skyPeak = SkyFlashEnvelope(_strikeAge);

        _frontMaterial.SetShaderParameter("elapsed", _age);
        _frontMaterial.SetShaderParameter("strength", _strength);
        _frontMaterial.SetShaderParameter("lightning", flash);
        _frontMaterial.SetShaderParameter("light_origin", _lightOrigin);
        _frontMaterial.SetShaderParameter("canvas_size", canvas);

        if (_backMaterial != null)
        {
            _backMaterial.SetShaderParameter("elapsed", _age);
            _backMaterial.SetShaderParameter("strength", _strength);
            _backMaterial.SetShaderParameter("lightning", flash);
            _backMaterial.SetShaderParameter("sky_peak", skyPeak);
            _backMaterial.SetShaderParameter("light_origin", _lightOrigin);
            _backMaterial.SetShaderParameter("cloud_seed", _cloudSeed);
            _backMaterial.SetShaderParameter("canvas_size", canvas);
        }

        if (GodotObject.IsInstanceValid(_skyBolts))
        {
            _skyBolts!.Scale = canvas / _strikeCanvasSize;
            _skyBolts.Modulate = new Color(1f, 1f, 1f, _hasForkedBolt ? skyPeak * _strength : 0f);
        }

        if (GodotObject.IsInstanceValid(_windPetals))
            _windPetals!.Modulate = new Color(1f, 1f, 1f, _strength);

        _onLightningRimChanged?.Invoke(Mathf.Clamp(flash * _strength, 0f, 1f));
    }
}
