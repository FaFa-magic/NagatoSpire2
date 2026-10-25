using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>Room-owned weather below combat UI; never changes global light or combat RNG.</summary>
public partial class NNagatoKamuiStormVfx : Control
{
    public const string ShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_kamui_storm.gdshader";
    public const float FadeInDuration = 1.2f;
    public const float FadeOutDuration = 0.75f;
    public const float FlashRiseDuration = 0.015f;
    public const float FlashHoldUntil = 0.40f;
    public const float FlashDuration = 1.80f;
    public const float SkyFlashDuration = 0.42f;
    private readonly RandomNumberGenerator _cosmeticRandom = new();
    private ShaderMaterial _material = null!;
    private Node2D _skyBolts = null!;
    private Vector2 _lightOrigin = new(0.17f, 0.17f);
    private Vector2 _strikeCanvasSize = Vector2.One;
    private bool _frontOfClouds = true;
    private float _cloudSeed;
    private float _age;
    private float _strength;
    private float _nextStrike = 2.8f;
    private float _strikeAge = -1f;
    private bool _ending;

    public Func<bool>? IsStormActive { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 0;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _cosmeticRandom.Randomize();
        _material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
        var veil = new ColorRect { Name = "StormVeil", MouseFilter = MouseFilterEnum.Ignore, Material = _material };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _skyBolts = new Node2D
        {
            Name = "SkyLightning",
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
        };
        AddChild(_skyBolts);
        UpdateMaterials(0f);
    }

    public void FadeOut() => _ending = true;

    public override void _Process(double delta)
    {
        if (IsStormActive?.Invoke() == false)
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
            _strikeAge += dt;
        if (!_ending)
        {
            _nextStrike -= dt;
            if (_nextStrike <= 0f)
            {
                BeginStrike();
                _nextStrike = _cosmeticRandom.RandfRange(5.5f, 9f);
            }
        }
        UpdateMaterials(FlashEnvelope(_strikeAge));
    }

    /// <summary>Near-instant strike, a brief brighter-than-normal crest, then a soft return to darkness.</summary>
    public static float FlashEnvelope(float age)
    {
        if (age < 0f || age >= FlashDuration)
            return 0f;
        if (age < FlashRiseDuration)
            return Mathf.SmoothStep(0f, 1f, age / FlashRiseDuration);
        if (age <= FlashHoldUntil)
            return 1f;
        return 1f - Mathf.SmoothStep(0f, 1f,
            (age - FlashHoldUntil) / (FlashDuration - FlashHoldUntil));
    }

    /// <summary>A single short sky flare on top of the longer illumination, never a rapid strobe.</summary>
    public static float SkyFlashEnvelope(float age)
    {
        if (age < 0f || age >= SkyFlashDuration)
            return 0f;
        float attack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(age / FlashRiseDuration, 0f, 1f));
        float decay = Mathf.Exp(-Math.Max(0f, age - FlashRiseDuration) * 8f);
        float tail = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((age - 0.25f) / (SkyFlashDuration - 0.25f), 0f, 1f));
        return attack * decay * tail;
    }

    private void BeginStrike()
    {
        _strikeAge = 0f;
        // Alternate cloud-depth treatments; placement and shape use visual RNG only.
        _frontOfClouds = !_frontOfClouds;
        float x = _cosmeticRandom.Randf() < 0.5f
            ? _cosmeticRandom.RandfRange(0.12f, 0.21f)
            : _cosmeticRandom.RandfRange(0.79f, 0.88f);
        _lightOrigin = new Vector2(x, _cosmeticRandom.RandfRange(0.14f, 0.20f));
        _cloudSeed = _cosmeticRandom.RandfRange(0f, 100f);
        foreach (Node child in _skyBolts.GetChildren())
            child.QueueFree();
        _strikeCanvasSize = new Vector2(Math.Max(Size.X, 1f), Math.Max(Size.Y, 1f));
        if (!_frontOfClouds)
            return;

        // Front-of-cloud strikes stay in a side sky opening, never through
        // the central tree trunk or the combatants' standing area.
        var points = new Vector2[19];
        float startY = 0.065f;
        float endY = 0.29f;
        float wander = 0f;
        for (int i = 0; i < points.Length; i++)
        {
            wander = Mathf.Clamp(wander + _cosmeticRandom.RandfRange(-13f, 13f), -34f, 34f);
            points[i] = new Vector2(x * Size.X + wander,
                Mathf.Lerp(startY, endY, i / (float)(points.Length - 1)) * Size.Y);
        }
        AddSkyBolt(points, 1f);
        for (int i = 0; i < 2; i++)
        {
            Vector2 start = points[7 + i * 4];
            float sign = i == 0 ? -1f : 1f;
            AddSkyBolt([start, start + new Vector2(22f * sign, 12f),
                start + new Vector2(43f * sign, 22f), start + new Vector2(58f * sign, 40f)], 0.55f);
        }
    }

    private void AddSkyBolt(Vector2[] points, float weight)
    {
        foreach (bool glow in new[] { true, false })
        {
            var taper = new Curve();
            taper.AddPoint(new Vector2(0f, 1f));
            taper.AddPoint(new Vector2(0.65f, 0.70f));
            taper.AddPoint(new Vector2(1f, 0.10f));
            _skyBolts.AddChild(new Line2D
            {
                Points = points,
                Width = (glow ? 8f : 1.6f) * weight,
                WidthCurve = taper,
                DefaultColor = glow ? new Color(0.63f, 0.77f, 1f, 0.18f * weight)
                    : new Color(0.92f, 0.96f, 1f, 0.92f * weight),
                UseParentMaterial = true,
                Antialiased = true
            });
        }
    }

    private void UpdateMaterials(float flash)
    {
        _material.SetShaderParameter("elapsed", _age);
        _material.SetShaderParameter("strength", _strength);
        _material.SetShaderParameter("lightning", flash);
        float skyPeak = SkyFlashEnvelope(_strikeAge);
        _material.SetShaderParameter("sky_peak", skyPeak);
        _material.SetShaderParameter("front_flash", _frontOfClouds ? 1f : 0f);
        _material.SetShaderParameter("light_origin", _lightOrigin);
        _material.SetShaderParameter("cloud_seed", _cloudSeed);
        _material.SetShaderParameter("canvas_size", Size);
        _skyBolts.Scale = Size / _strikeCanvasSize;
        _skyBolts.Modulate = new Color(1f, 1f, 1f, _frontOfClouds ? skyPeak * _strength : 0f);
    }
}
