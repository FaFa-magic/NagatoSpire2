using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Phase 1 "Divine Miko Advent" ("神子降临") boss entrance sequence for NagatoBoss:
/// 1. Warm sacred dusk dim + cinema letterbox glide
/// 2. Rotating golden-sakura Shinto mandala seal blooms on the Sacred Sakura pond water
/// 3. Descending golden-sakura light pillar & luminous expanding water ripples
/// 4. Nagato descends from radiant white-gold light into full color with a sweeping petal cascade & ceremonial title
/// </summary>
[GlobalClass]
public partial class NNagatoBossIntroVfx : Control
{
    public const string PillarShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_divine_advent.gdshader";
    public const string SealRingTexturePath = "res://NagatoSpire2/images/vfx/boss/nagato_divine_seal_ring.png";
    private const string PetalTexturePath = "res://NagatoSpire2/images/vfx/sakura.png";
    private const string ChimeSfx = "event:/sfx/ui/enchant_shimmer";

    private const float TotalDuration = 2.15f;

    private readonly TaskCompletionSource _finished = new();
    private NCreature? _creatureNode;
    private Node2D? _spineVisuals;
    private Vector2 _baseSpinePos;
    private Control? _backContainer;
    private Node2D? _backRoot;
    private Node2D? _sealRingPivot;
    private Sprite2D? _sealRing;
    private ColorRect? _pillarRect;
    private ShaderMaterial? _pillarMaterial;
    private ColorRect? _dimVeil;
    private ColorRect? _topBar;
    private ColorRect? _bottomBar;
    private Label? _bannerLabel;
    private CpuParticles2D? _petals;

    private string _bannerText = "";
    private float _age;
    private float _speed = 1f;
    private bool _triggeredPose;
    private bool _burstPetals;
    private bool _restored;

    public static Task PlayAsync(NagatoBoss boss, LocString bannerLoc)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsOverOrEnding ||
            NCombatRoom.Instance is not { } room || boss.Creature.GetCreatureNode() is not { } creatureNode)
            return Task.CompletedTask;

        var vfx = new NNagatoBossIntroVfx
        {
            Name = "NagatoBossIntroVfx",
            _creatureNode = creatureNode,
            _backContainer = room.BackCombatVfxContainer,
            _bannerText = bannerLoc.GetFormattedText(),
            _speed = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 1.32f : 1f
        };
        room.CombatVfxContainer.AddChild(vfx);
        return vfx._finished.Task;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 40;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _spineVisuals = _creatureNode?.Visuals.GetNodeOrNull<Node2D>("Visuals");
        if (GodotObject.IsInstanceValid(_spineVisuals))
        {
            _baseSpinePos = _spineVisuals!.Position;
            _spineVisuals.Position = _baseSpinePos + new Vector2(0f, -72f);
            _spineVisuals.Modulate = new Color(2.4f, 2.2f, 1.9f, 0f);
        }

        // Back-layer elements behind Nagato on the Sacred Sakura pond
        if (GodotObject.IsInstanceValid(_backContainer))
        {
            _backRoot = new Node2D { Name = "NagatoAdventBackRoot" };
            _backContainer!.AddChild(_backRoot);

            Vector2 footPos = ResolveNagatoFootIn(_backContainer);

            // Perspective-flattened rotating Shinto sakura seal ring on the water surface
            if (ResourceLoader.Exists(SealRingTexturePath))
            {
                _sealRingPivot = new Node2D
                {
                    Name = "SealRingPerspective",
                    Position = footPos + new Vector2(0f, -8f),
                    Scale = new Vector2(1.0f, 0.30f)
                };
                _sealRing = new Sprite2D
                {
                    Texture = ResourceLoader.Load<Texture2D>(SealRingTexturePath),
                    Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
                    Modulate = new Color(1f, 0.90f, 0.68f, 0f),
                    Scale = Vector2.One * 0.25f
                };
                _sealRingPivot.AddChild(_sealRing);
                _backRoot.AddChild(_sealRingPivot);
            }

            // Descending golden-sakura divine light pillar & water ripples
            _pillarMaterial = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(PillarShaderPath) };
            _pillarRect = new ColorRect
            {
                Name = "DivineLightPillar",
                Material = _pillarMaterial,
                MouseFilter = MouseFilterEnum.Ignore,
                Position = new Vector2(footPos.X - 310f, footPos.Y - 760f),
                Size = new Vector2(620f, 900f)
            };
            _backRoot.AddChild(_pillarRect);
        }

        // Subtle warm sacred twilight dim veil across combat room
        _dimVeil = new ColorRect
        {
            Color = new Color(0.08f, 0.04f, 0.12f, 0f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _dimVeil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_dimVeil);

        // Sweeping golden-sakura blossom burst radiating around Nagato
        if (ResourceLoader.Exists(PetalTexturePath))
        {
            var ramp = new Gradient();
            ramp.Offsets = [0f, 0.16f, 0.72f, 1f];
            ramp.Colors =
            [
                new Color(1f, 0.92f, 0.78f, 0f),
                new Color(1f, 0.74f, 0.84f, 0.95f),
                new Color(1f, 0.62f, 0.76f, 0.75f),
                new Color(1f, 0.82f, 0.90f, 0f)
            ];
            Vector2 localCenter = ResolveNagatoFootIn(this) + new Vector2(0f, -150f);
            _petals = new CpuParticles2D
            {
                Name = "AdventSakuraCascade",
                Position = localCenter,
                Amount = 95,
                Texture = ResourceLoader.Load<Texture2D>(PetalTexturePath),
                Lifetime = 2.0f,
                OneShot = true,
                Explosiveness = 0.65f,
                EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
                EmissionSphereRadius = 70f,
                Direction = new Vector2(-0.35f, -0.45f),
                Spread = 165f,
                Gravity = new Vector2(-42f, 55f),
                InitialVelocityMin = 120f,
                InitialVelocityMax = 360f,
                AngularVelocityMin = -240f,
                AngularVelocityMax = 240f,
                ScaleAmountMin = 0.30f,
                ScaleAmountMax = 0.66f,
                ColorRamp = ramp,
                Emitting = false
            };
            AddChild(_petals);
        }

        // Sleek cinema letterbox bars
        _topBar = new ColorRect { Color = new Color(0.02f, 0.015f, 0.04f, 0.92f), MouseFilter = MouseFilterEnum.Ignore };
        _bottomBar = new ColorRect { Color = new Color(0.02f, 0.015f, 0.04f, 0.92f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_topBar);
        AddChild(_bottomBar);

        // Frameless ceremonial Miko title floating gracefully near upper-center
        var font = new SystemFont { FontNames = ["Noto Serif CJK SC", "Microsoft YaHei", "Yu Gothic", "Georgia"] };
        _bannerLabel = new Label
        {
            Text = _bannerText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color(1f, 1f, 1f, 0f)
        };
        _bannerLabel.AddThemeFontOverride("font", font);
        _bannerLabel.AddThemeFontSizeOverride("font_size", 46);
        _bannerLabel.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 0.80f, 1f));
        _bannerLabel.AddThemeColorOverride("font_outline_color", new Color(0.16f, 0.05f, 0.11f, 0.94f));
        _bannerLabel.AddThemeColorOverride("font_shadow_color", new Color(0.05f, 0.02f, 0.06f, 0.86f));
        _bannerLabel.AddThemeConstantOverride("outline_size", 8);
        _bannerLabel.AddThemeConstantOverride("shadow_offset_y", 4);
        AddChild(_bannerLabel);

        SfxCmd.Play(ChimeSfx);
        UpdateLayoutAndVisuals();
    }

    public override void _Process(double delta)
    {
        if (CombatManager.Instance.IsOverOrEnding || !GodotObject.IsInstanceValid(_creatureNode))
        {
            FinishAndClean();
            return;
        }

        _age += (float)delta * _speed;

        if (!_triggeredPose && _age >= 0.34f)
        {
            _triggeredPose = true;
            _creatureNode!.SetAnimationTrigger("Advent");
        }

        if (!_burstPetals && _age >= 0.42f)
        {
            _burstPetals = true;
            if (GodotObject.IsInstanceValid(_petals))
                _petals!.Emitting = true;
        }

        UpdateLayoutAndVisuals();

        if (_age >= TotalDuration)
            FinishAndClean();
    }

    private void UpdateLayoutAndVisuals()
    {
        Vector2 size = Size.X > 1f ? Size : new Vector2(1920f, 1080f);

        // Keep sacred pillar, seal ring, and petals locked tightly to Nagato's live position across any resolution
        if (GodotObject.IsInstanceValid(_backContainer))
        {
            Vector2 footBack = ResolveNagatoFootIn(_backContainer!);
            if (GodotObject.IsInstanceValid(_sealRingPivot))
                _sealRingPivot!.Position = footBack + new Vector2(0f, -8f);
            if (GodotObject.IsInstanceValid(_pillarRect))
                _pillarRect!.Position = new Vector2(footBack.X - 310f, footBack.Y - 760f);
        }
        if (GodotObject.IsInstanceValid(_petals))
            _petals!.Position = ResolveNagatoFootIn(this) + new Vector2(0f, -150f);

        // Cinema bar height: smoothly enters [0..0.28], retracts [1.68..2.12]
        float barIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(_age / 0.28f, 0f, 1f));
        float barOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.65f) / 0.46f, 0f, 1f));
        float barH = 54f * barIn * barOut;
        if (_topBar != null)
        {
            _topBar.Position = Vector2.Zero;
            _topBar.Size = new Vector2(size.X, barH);
        }
        if (_bottomBar != null)
        {
            _bottomBar.Position = new Vector2(0f, size.Y - barH);
            _bottomBar.Size = new Vector2(size.X, barH);
        }

        // Warm dusk veil
        float dimAlpha = 0.28f * barIn * barOut;
        if (_dimVeil != null)
            _dimVeil.Color = new Color(0.08f, 0.04f, 0.12f, dimAlpha);

        // Pillar & water ripples: bright rise [0..0.50], serene hold, fade [1.35..2.05]
        float pillarIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(_age / 0.45f, 0f, 1f));
        float pillarOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.32f) / 0.72f, 0f, 1f));
        float pillarAlpha = pillarIn * pillarOut * 1.15f;
        float rippleT = Mathf.Clamp((_age - 0.12f) / 1.55f, 0f, 1f);
        if (_pillarMaterial != null)
        {
            _pillarMaterial.SetShaderParameter("elapsed", _age);
            _pillarMaterial.SetShaderParameter("pillar_alpha", pillarAlpha);
            _pillarMaterial.SetShaderParameter("ripple_progress", rippleT);
        }

        // Sacred seal ring bloom & majestic slow rotation
        if (GodotObject.IsInstanceValid(_sealRing))
        {
            float ringIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.06f) / 0.48f, 0f, 1f));
            float ringOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.40f) / 0.65f, 0f, 1f));
            _sealRing!.Rotation = _age * 0.42f;
            _sealRing.Scale = Vector2.One * Mathf.Lerp(0.32f, 0.92f, ringIn);
            _sealRing.Modulate = new Color(1f, 0.92f, 0.72f, ringIn * ringOut * 0.92f);
        }

        // Nagato graceful divine descent & glow-to-color manifestation [0.22..1.18]
        if (GodotObject.IsInstanceValid(_spineVisuals))
        {
            float descendT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.20f) / 0.82f, 0f, 1f));
            float revealA = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.18f) / 0.44f, 0f, 1f));
            float glow = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.48f) / 0.72f, 0f, 1f));
            _spineVisuals!.Position = _baseSpinePos + new Vector2(0f, -72f * (1f - descendT));
            _spineVisuals.Modulate = new Color(
                Mathf.Lerp(1f, 2.3f, glow),
                Mathf.Lerp(1f, 2.05f, glow),
                Mathf.Lerp(1f, 1.80f, glow),
                revealA);
        }

        // Ceremonial title glide [0.55..1.85]
        if (_bannerLabel != null)
        {
            float bIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.50f) / 0.34f, 0f, 1f));
            float bOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.50f) / 0.40f, 0f, 1f));
            float driftY = (1f - bIn) * 14f;
            _bannerLabel.Position = new Vector2(size.X * 0.15f, size.Y * 0.145f + driftY);
            _bannerLabel.Size = new Vector2(size.X * 0.70f, 70f);
            _bannerLabel.Modulate = new Color(1f, 1f, 1f, bIn * bOut);
        }
    }

    private Vector2 ResolveNagatoFootIn(Control targetContainer)
    {
        if (GodotObject.IsInstanceValid(_creatureNode))
        {
            Transform2D inv = targetContainer.GetGlobalTransformWithCanvas().AffineInverse();
            return inv * _creatureNode!.Visuals.GlobalPosition;
        }
        return new Vector2(1380f, 710f);
    }

    private void RestoreCreatureState()
    {
        if (_restored)
            return;
        _restored = true;
        if (GodotObject.IsInstanceValid(_spineVisuals))
        {
            _spineVisuals!.Position = _baseSpinePos;
            _spineVisuals.Modulate = Colors.White;
        }
        if (GodotObject.IsInstanceValid(_backRoot) && !_backRoot!.IsQueuedForDeletion())
            _backRoot.QueueFree();
    }

    private void FinishAndClean()
    {
        RestoreCreatureState();
        _finished.TrySetResult();
        if (!IsQueuedForDeletion())
            QueueFree();
    }

    public override void _ExitTree()
    {
        RestoreCreatureState();
        _finished.TrySetResult();
    }
}
