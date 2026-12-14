using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Multi-layered living ink-black cursed flame ("墨染黑炎") + glowing crimson eyes attached to NagatoBoss.
/// Split across back mantle (behind SpineSprite) and foreground wisps, embers, ash, and bone-tracked crimson eyes
/// (in front of SpineSprite) so Nagato stands genuinely enveloped inside living black fire.
/// </summary>
[GlobalClass]
public partial class NNagatoKamuiAuraVfx : Node2D
{
    public const string ShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_kamui_aura.gdshader";
    private const string PetalTexturePath = "res://NagatoSpire2/images/vfx/sakura.png";
    private const string ForegroundNodeName = "KamuiAuraForeground";

    private ShaderMaterial _backMaterial = null!;
    private ShaderMaterial _frontMaterial = null!;
    private TextureRect _shadowPool = null!;
    private Node2D? _foregroundRoot;
    private CpuParticles2D? _crimsonEmbers;
    private CpuParticles2D? _blackAsh;
    private NNagatoCrimsonEyesOverlay? _eyesOverlay;

    private float _age;
    private float _alpha;
    private float _intensity = 1f;
    private float _burstTimer = -1f;
    private float _lightningRim;
    private float _darknessHighlight;
    private bool _active;
    private bool _extinguishing;

    public bool IsActive => _active;

    public static (NNagatoKamuiAuraVfx Back, Node2D Front) Attach(NCreatureVisuals visuals, bool startActive)
    {
        var back = new NNagatoKamuiAuraVfx { Name = "KamuiAura", Visible = startActive };
        visuals.AddChild(back);
        visuals.MoveChild(back, 0);

        var front = new Node2D { Name = ForegroundNodeName, Visible = startActive };
        visuals.AddChild(front);

        back.BindForeground(visuals, front, startActive);
        return (back, front);
    }

    private void BindForeground(NCreatureVisuals visuals, Node2D front, bool startActive)
    {
        _foregroundRoot = front;
        Shader shader = ResourceLoader.Load<Shader>(ShaderPath);

        // 1. Back layer: obsidian shadow pool at feet + broad towering black-crimson flame mantle
        _shadowPool = new TextureRect
        {
            Name = "CursedShadowPool",
            Texture = CreateRadialTexture(
                new Color(0.03f, 0.01f, 0.05f, 0.86f),
                new Color(0.24f, 0.02f, 0.08f, 0.42f),
                new Color(0.05f, 0.01f, 0.04f, 0f)),
            Position = new Vector2(-210f, -38f),
            Size = new Vector2(420f, 88f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(_shadowPool);

        _backMaterial = new ShaderMaterial { Shader = shader };
        _backMaterial.SetShaderParameter("layer_mode", 0f);
        AddChild(new ColorRect
        {
            Name = "BackBlackFlame",
            Position = new Vector2(-295f, -485f),
            Size = new Vector2(590f, 520f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _backMaterial
        });

        // 2. Front layer: curling foreground black flame wisps (hollow face center so eyes & expression pop)
        _frontMaterial = new ShaderMaterial { Shader = shader };
        _frontMaterial.SetShaderParameter("layer_mode", 1f);
        front.AddChild(new ColorRect
        {
            Name = "FrontBlackFlame",
            Position = new Vector2(-250f, -415f),
            Size = new Vector2(500f, 445f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _frontMaterial
        });

        // 3. Rising incandescent crimson-gold sparks spiraling out of the black flames
        Texture2D sparkTex = CreateRadialTexture(
            new Color(1f, 0.94f, 0.90f, 1f),
            new Color(1f, 0.24f, 0.42f, 0.72f),
            new Color(0.75f, 0.05f, 0.16f, 0f), 32, 32);
        var emberRamp = new Gradient();
        emberRamp.Offsets = [0f, 0.2f, 0.72f, 1f];
        emberRamp.Colors =
        [
            new Color(1f, 0.78f, 0.80f, 0f),
            new Color(1f, 0.24f, 0.40f, 1f),
            new Color(0.95f, 0.12f, 0.26f, 0.75f),
            new Color(0.25f, 0.02f, 0.08f, 0f)
        ];
        _crimsonEmbers = new CpuParticles2D
        {
            Name = "CrimsonEmbers",
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Position = new Vector2(0f, -95f),
            Amount = 42,
            Texture = sparkTex,
            Lifetime = 2.1f,
            Preprocess = 0.8f,
            LocalCoords = true,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(130f, 115f),
            Direction = new Vector2(-0.32f, -1f),
            Spread = 32f,
            Gravity = new Vector2(-38f, -140f),
            InitialVelocityMin = 65f,
            InitialVelocityMax = 165f,
            ScaleAmountMin = 0.14f,
            ScaleAmountMax = 0.44f,
            ColorRamp = emberRamp,
            Emitting = startActive
        };
        front.AddChild(_crimsonEmbers);

        // 4. Charred obsidian ink droplets & burnt dark sakura petals swept into the storm wind
        Texture2D? petalTex = ResourceLoader.Exists(PetalTexturePath)
            ? ResourceLoader.Load<Texture2D>(PetalTexturePath)
            : sparkTex;
        var ashRamp = new Gradient();
        ashRamp.Offsets = [0f, 0.18f, 0.75f, 1f];
        ashRamp.Colors =
        [
            new Color(0.06f, 0.02f, 0.06f, 0f),
            new Color(0.05f, 0.02f, 0.05f, 0.92f),
            new Color(0.24f, 0.03f, 0.09f, 0.68f),
            new Color(0.03f, 0.01f, 0.04f, 0f)
        ];
        _blackAsh = new CpuParticles2D
        {
            Name = "BlackInkAsh",
            Position = new Vector2(0f, -135f),
            Amount = 26,
            Texture = petalTex,
            Lifetime = 2.6f,
            Preprocess = 0.6f,
            LocalCoords = true,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(145f, 140f),
            Direction = new Vector2(-0.48f, -0.88f),
            Spread = 38f,
            Gravity = new Vector2(-85f, -95f),
            InitialVelocityMin = 50f,
            InitialVelocityMax = 130f,
            AngularVelocityMin = -210f,
            AngularVelocityMax = 210f,
            ScaleAmountMin = 0.18f,
            ScaleAmountMax = 0.42f,
            ColorRamp = ashRamp,
            Emitting = startActive
        };
        front.AddChild(_blackAsh);

        // 5. Live SpineBoneNode-tracked glowing crimson eyes ("绯红双瞳")
        _eyesOverlay = new NNagatoCrimsonEyesOverlay { Name = "CrimsonEyesOverlay" };
        _eyesOverlay.Bind(visuals);
        front.AddChild(_eyesOverlay);

        _active = startActive;
        _alpha = startActive ? 1f : 0f;
        _intensity = 1f;
        ApplyVisualState();
    }

    public void Ignite(bool withBurst = true)
    {
        _active = true;
        _extinguishing = false;
        Visible = true;
        if (GodotObject.IsInstanceValid(_foregroundRoot))
            _foregroundRoot!.Visible = true;
        if (GodotObject.IsInstanceValid(_crimsonEmbers))
            _crimsonEmbers!.Emitting = true;
        if (GodotObject.IsInstanceValid(_blackAsh))
            _blackAsh!.Emitting = true;
        _burstTimer = withBurst ? 0f : -1f;
        if (withBurst)
        {
            _alpha = Math.Max(_alpha, 0.25f);
            _intensity = 1.95f;
        }
    }

    public void Extinguish()
    {
        _extinguishing = true;
        if (GodotObject.IsInstanceValid(_crimsonEmbers))
            _crimsonEmbers!.Emitting = false;
        if (GodotObject.IsInstanceValid(_blackAsh))
            _blackAsh!.Emitting = false;
    }

    public void SetStormLightningRim(float rim) => _lightningRim = Mathf.Clamp(rim, 0f, 1f);

    public void SetDarknessEyeFlare(float amount)
    {
        _darknessHighlight = Mathf.Clamp(amount, 0f, 1f);
        if (GodotObject.IsInstanceValid(_eyesOverlay))
            _eyesOverlay!.DarknessFlare = _darknessHighlight;
    }

    public override void _Process(double delta)
    {
        if (!_active && _alpha <= 0f)
            return;

        float dt = (float)delta;
        _age += dt;

        if (_extinguishing)
        {
            _alpha = Mathf.MoveToward(_alpha, 0f, dt / 0.65f);
            if (_alpha <= 0f)
            {
                _active = false;
                Visible = false;
                if (GodotObject.IsInstanceValid(_foregroundRoot))
                    _foregroundRoot!.Visible = false;
                return;
            }
        }
        else
        {
            _alpha = Mathf.MoveToward(_alpha, 1f, dt / 0.42f);
        }

        if (_burstTimer >= 0f)
        {
            _burstTimer += dt;
            float t = Mathf.Clamp(_burstTimer / 0.95f, 0f, 1f);
            _intensity = Mathf.Lerp(1.95f, 1f, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f)
                _burstTimer = -1f;
        }
        else
        {
            _intensity = 1f + 0.08f * Mathf.Sin(_age * 3.1f) + _darknessHighlight * 0.28f;
        }

        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        float wind = -0.22f - 0.05f * Mathf.Sin(_age * 0.65f);
        Color mod = new(1f, 1f, 1f, _alpha);
        Modulate = mod;
        if (GodotObject.IsInstanceValid(_foregroundRoot))
            _foregroundRoot!.Modulate = mod;

        foreach (ShaderMaterial? mat in new[] { _backMaterial, _frontMaterial })
        {
            if (mat == null)
                continue;
            mat.SetShaderParameter("elapsed", _age);
            mat.SetShaderParameter("intensity", _intensity);
            mat.SetShaderParameter("wind_lean", wind);
            mat.SetShaderParameter("lightning_rim", _lightningRim);
            mat.SetShaderParameter("dark_highlight", _darknessHighlight);
        }

        if (GodotObject.IsInstanceValid(_eyesOverlay))
        {
            _eyesOverlay!.Intensity = _alpha;
            _eyesOverlay.DarknessFlare = _darknessHighlight;
        }
    }

    private static GradientTexture2D CreateRadialTexture(Color center, Color mid, Color edge, int width = 128, int height = 64)
    {
        var gradient = new Gradient();
        gradient.Offsets = [0f, 0.48f, 1f];
        gradient.Colors = [center, mid, edge];
        return new GradientTexture2D
        {
            Gradient = gradient,
            Width = width,
            Height = height,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f)
        };
    }

    /// <summary>
    /// Tracks Nagato's Spine eye1/eye2 bones via native SpineBoneNode and renders glowing crimson eyes
    /// with horizontal anime gleam flares and storm-swept scarlet energy trails.
    /// </summary>
    private sealed partial class NNagatoCrimsonEyesOverlay : Node2D
    {
        private static readonly Vector2 FallbackEye1 = new(14.5f, -144.2f);
        private static readonly Vector2 FallbackEye2 = new(-34.0f, -144.5f);

        private Node2D? _eye1Bone;
        private Node2D? _eye2Bone;
        private float _age;

        public float Intensity { get; set; }
        public float DarknessFlare { get; set; }

        public void Bind(NCreatureVisuals visuals)
        {
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            ZIndex = 4;
            _eye1Bone = visuals.GetNodeOrNull<Node2D>("Visuals/Eye1Bone");
            _eye2Bone = visuals.GetNodeOrNull<Node2D>("Visuals/Eye2Bone");
        }

        public override void _Process(double delta)
        {
            _age += (float)delta;
            if (Intensity > 0.01f)
                QueueRedraw();
        }

        public override void _Draw()
        {
            if (Intensity <= 0.01f)
                return;

            Vector2 leftEye = ResolveEyeLocal(_eye2Bone, FallbackEye2);
            Vector2 rightEye = ResolveEyeLocal(_eye1Bone, FallbackEye1);
            float pulse = 0.88f + 0.12f * Mathf.Sin(_age * 6.5f);
            float boost = Intensity * pulse * (1f + DarknessFlare * 0.9f);

            DrawGlowingEye(leftEye, boost, 0f);
            DrawGlowingEye(rightEye, boost, 1.7f);
        }

        private Vector2 ResolveEyeLocal(Node2D? boneNode, Vector2 fallback)
        {
            if (GodotObject.IsInstanceValid(boneNode) && boneNode!.IsInsideTree())
            {
                Vector2 local = ToLocal(boneNode.GlobalPosition);
                // Sanity-check bone position stays inside Nagato's head bounds
                if (local.Y < -60f && local.Y > -300f && Mathf.Abs(local.X) < 120f)
                    return local;
            }
            return fallback;
        }

        private void DrawGlowingEye(Vector2 pos, float boost, float phase)
        {
            // Wide soft crimson aura
            DrawCircle(pos, 18f + DarknessFlare * 10f, new Color(1f, 0.08f, 0.22f, 0.24f * boost));
            DrawCircle(pos, 10f + DarknessFlare * 4f, new Color(1f, 0.16f, 0.32f, 0.56f * boost));
            // Intense scarlet iris core + white-pink hot spark
            DrawCircle(pos, 5.2f + DarknessFlare * 1.4f, new Color(1f, 0.32f, 0.44f, 0.92f * boost));
            DrawCircle(pos, 2.5f + DarknessFlare * 0.8f, new Color(1f, 0.90f, 0.92f, 0.98f * boost));

            // Razor-sharp horizontal anime glint streak (stretches dramatically in blackout reveal!)
            float flareHalf = 14f + DarknessFlare * 46f;
            float flareH = 1.6f + DarknessFlare * 1.8f;
            DrawLine(pos + new Vector2(-flareHalf, 0f), pos + new Vector2(flareHalf, 0f),
                new Color(1f, 0.18f, 0.34f, (0.45f + DarknessFlare * 0.55f) * boost), flareH * 2.2f, true);
            DrawLine(pos + new Vector2(-flareHalf * 0.6f, 0f), pos + new Vector2(flareHalf * 0.6f, 0f),
                new Color(1f, 0.86f, 0.88f, (0.55f + DarknessFlare * 0.45f) * boost), flareH, true);

            // Flowing scarlet energy wisps streaming back in the storm wind from each eye
            const int segments = 7;
            var pts = new Vector2[segments];
            var cols = new Color[segments];
            float trailLen = 30f + DarknessFlare * 34f;
            for (int i = 0; i < segments; i++)
            {
                float f = i / (float)(segments - 1);
                float sway = Mathf.Sin(_age * 7.2f - f * 5.2f + phase) * (2.5f + f * 6.5f);
                pts[i] = pos + new Vector2(-f * trailLen, -f * (8f + DarknessFlare * 8f) + sway);
                cols[i] = new Color(1f, 0.14f + (1f - f) * 0.25f, 0.28f, (1f - f) * (1f - f) * (0.48f + DarknessFlare * 0.42f) * boost);
            }
            DrawPolylineColors(pts, cols, 3.2f + DarknessFlare * 1.6f, true);
        }
    }
}
