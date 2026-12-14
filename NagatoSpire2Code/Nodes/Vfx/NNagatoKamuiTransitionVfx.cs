using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Phase 1 Death -> Phase 2 Turn Awakening Transition ("神威觉醒转场") inspired by Limbus Company & Azur Lane:
/// - Stage 1 (0.00-0.55s): Ink-eclipse blackout surges across the arena, cinema bars lock in
/// - Stage 2 (0.55-1.85s): Diagonal ink-flame slash opens Nagato's close-up cut-in — crimson eyes ignite first
///   out of total darkness with twin horizontal scarlet eye-gleam flares + awakening quote
/// - Stage 3 (1.85-2.62s): Cut-in slashes shut onto total darkness behind Nagato's live Spine ("skill" pose) —
///   dark silhouette stands alone in the pitch dark as her glowing crimson eyes & roaring black flames erupt!
/// - Stage 4 (2.62-3.45s): Colossal forked thunderbolt tears down with a blinding 2-frame impact flash, hard-cutting
///   straight into the dark torrential rainstorm & Phase 2 Divine Might banner!
/// </summary>
[GlobalClass]
public partial class NNagatoKamuiTransitionVfx : Control
{
    public const string CutInTexturePath = "res://NagatoSpire2/images/vfx/boss/nagato_kamui_cutin.png";
    public const string CutInShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_kamui_cutin.gdshader";

    private const string DarkPlungeSfx = "event:/sfx/characters/defect/defect_dark_channel";
    private const string SoulFlameSfx = "event:/sfx/enemy/enemy_attacks/spectral_knight/spectral_knight_soul_flame";
    private const string DemonFlameSfx = "event:/sfx/enemy/enemy_attacks/knowledge_demon/knowledge_demon_flame";
    private const string LightningClapSfx = "event:/sfx/characters/defect/defect_lightning_evoke";

    // Measured crimson eye UV centers inside nagato_kamui_cutin.png (1920x1080)
    private static readonly Vector2 CutInLeftEyeUv = new(0.4513f, 0.5070f);
    private static readonly Vector2 CutInRightEyeUv = new(0.5583f, 0.5049f);

    private const float CutInStart = 0.52f;
    private const float EyeFlareTime = 0.62f;
    private const float SpineDarkRevealTime = 1.84f;
    private const float ThunderClimaxTime = 2.64f;
    private const float TotalDuration = 3.45f;

    private readonly TaskCompletionSource _climaxReached = new();
    private readonly TaskCompletionSource _finished = new();
    private NagatoBoss _boss = null!;
    private NCreature? _creatureNode;
    private Node2D? _spineVisuals;
    private Control? _backContainer;

    private ColorRect? _backBlackout;
    private ColorRect? _frontBlackout;
    private TextureRect? _cutInRect;
    private ShaderMaterial? _cutInMaterial;
    private Node2D? _eyeFlareLayer;
    private Node2D? _climaxBoltLayer;
    private ColorRect? _flashOverlay;
    private ColorRect? _topBar;
    private ColorRect? _bottomBar;
    private Label? _quoteLabel;
    private Label? _bannerLabel;

    private string _quoteText = "";
    private string _bannerText = "";
    private float _age;
    private float _speed = 1f;
    private float _eyeFlareAlpha;
    private float _eyeFlareWidth;
    private float _cutInZoom = 1.0f;
    private bool _firedEyeSfx;
    private bool _firedSpineReveal;
    private bool _firedThunderClimax;
    private bool _restored;

    public Task WaitForThunderClimaxAsync() => _climaxReached.Task;
    public Task WaitForFinishedAsync() => _finished.Task;

    public static NNagatoKamuiTransitionVfx? Start(NagatoBoss boss, LocString quoteLoc, LocString bannerLoc)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsOverOrEnding ||
            NCombatRoom.Instance is not { } room || boss.Creature.GetCreatureNode() is not { } creatureNode)
            return null;

        var vfx = new NNagatoKamuiTransitionVfx
        {
            Name = "NagatoKamuiTransitionVfx",
            _boss = boss,
            _creatureNode = creatureNode,
            _backContainer = room.BackCombatVfxContainer,
            _quoteText = quoteLoc.GetFormattedText(),
            _bannerText = bannerLoc.GetFormattedText(),
            _speed = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 1.28f : 1f
        };
        room.CombatVfxContainer.AddChild(vfx);
        return vfx;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 60;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _spineVisuals = _creatureNode?.Visuals.GetNodeOrNull<Node2D>("Visuals");

        // Pitch-black stage curtain placed in BackCombatVfxContainer at ZIndex = 0 (strictly BEHIND EnemyContainer)
        // so during Stage 3 Nagato's live Spine silhouette stands alone in pitch darkness with glowing crimson eyes!
        if (GodotObject.IsInstanceValid(_backContainer))
        {
            _backBlackout = new ColorRect
            {
                Name = "NagatoKamuiBackBlackout",
                Color = new Color(0.01f, 0.008f, 0.02f, 0f),
                MouseFilter = MouseFilterEnum.Ignore
            };
            _backBlackout.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _backContainer!.AddChild(_backBlackout);
        }

        // Front blackout veil (covers everything during Stage 1-2, clears smoothly in Stage 3 to expose Nagato in the dark!)
        _frontBlackout = new ColorRect
        {
            Name = "FrontBlackout",
            Color = new Color(0.01f, 0.008f, 0.02f, 0f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _frontBlackout.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_frontBlackout);

        // Close-up Crimson-Eyed Awakening Cut-In with slash-aperture shader
        if (ResourceLoader.Exists(CutInTexturePath) && ResourceLoader.Exists(CutInShaderPath))
        {
            _cutInMaterial = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(CutInShaderPath) };
            _cutInRect = new TextureRect
            {
                Name = "KamuiCutIn",
                Texture = ResourceLoader.Load<Texture2D>(CutInTexturePath),
                Material = _cutInMaterial,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = MouseFilterEnum.Ignore,
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            _cutInRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(_cutInRect);
        }

        // Additive horizontal crimson eye-gleam flash directly over the cut-in's exact eye positions
        _eyeFlareLayer = new Node2D
        {
            Name = "CutInEyeFlares",
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
        };
        _eyeFlareLayer.Draw += DrawCutInEyeFlares;
        AddChild(_eyeFlareLayer);

        // Colossal climax forked thunderbolt for Stage 4 reveal
        _climaxBoltLayer = new Node2D
        {
            Name = "ClimaxThunderbolt",
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Modulate = new Color(1f, 1f, 1f, 0f)
        };
        BuildClimaxThunderbolt();
        AddChild(_climaxBoltLayer);

        // Cinema letterbox bars
        _topBar = new ColorRect { Color = new Color(0.012f, 0.008f, 0.02f, 0.98f), MouseFilter = MouseFilterEnum.Ignore };
        _bottomBar = new ColorRect { Color = new Color(0.012f, 0.008f, 0.02f, 0.98f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_topBar);
        AddChild(_bottomBar);

        var font = new SystemFont { FontNames = ["Noto Serif CJK SC", "Microsoft YaHei", "Yu Gothic", "Georgia"] };

        // Frameless dramatic awakening quote under the cut-in slash
        _quoteLabel = new Label
        {
            Text = _quoteText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color(1f, 1f, 1f, 0f)
        };
        _quoteLabel.AddThemeFontOverride("font", font);
        _quoteLabel.AddThemeFontSizeOverride("font_size", 32);
        _quoteLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.92f, 0.92f, 1f));
        _quoteLabel.AddThemeColorOverride("font_outline_color", new Color(0.18f, 0.02f, 0.06f, 0.96f));
        _quoteLabel.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.0f, 0.02f, 0.92f));
        _quoteLabel.AddThemeConstantOverride("outline_size", 7);
        _quoteLabel.AddThemeConstantOverride("shadow_offset_y", 3);
        AddChild(_quoteLabel);

        // Phase 2 Boss Title reveal right after lightning strikes
        _bannerLabel = new Label
        {
            Text = _bannerText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color(1f, 1f, 1f, 0f)
        };
        _bannerLabel.AddThemeFontOverride("font", font);
        _bannerLabel.AddThemeFontSizeOverride("font_size", 50);
        _bannerLabel.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.90f, 1f));
        _bannerLabel.AddThemeColorOverride("font_outline_color", new Color(0.32f, 0.03f, 0.09f, 0.98f));
        _bannerLabel.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.01f, 0.04f, 0.94f));
        _bannerLabel.AddThemeConstantOverride("outline_size", 10);
        _bannerLabel.AddThemeConstantOverride("shadow_offset_y", 4);
        AddChild(_bannerLabel);

        // Full-screen lightning impact flash (topmost)
        _flashOverlay = new ColorRect
        {
            Name = "ClimaxLightningFlash",
            Color = new Color(0.92f, 0.96f, 1f, 0f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _flashOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_flashOverlay);

        SfxCmd.Play(DarkPlungeSfx);
        NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Normal);
        UpdateVisuals();
    }

    public override void _Process(double delta)
    {
        if (CombatManager.Instance.IsOverOrEnding || !GodotObject.IsInstanceValid(_creatureNode))
        {
            _climaxReached.TrySetResult();
            FinishAndClean();
            return;
        }

        _age += (float)delta * _speed;

        // Beat 2: Crimson eyes ignite in pitch dark!
        if (!_firedEyeSfx && _age >= EyeFlareTime)
        {
            _firedEyeSfx = true;
            SfxCmd.Play(SoulFlameSfx);
        }

        // Beat 3: Live Spine rises in pitch darkness with blazing red eyes & erupting black flames!
        if (!_firedSpineReveal && _age >= SpineDarkRevealTime)
        {
            _firedSpineReveal = true;
            _creatureNode!.SetAnimationTrigger("Revive");
            _boss.IgniteKamuiAura(withBurst: true, darknessEyeFlare: 1f);
            SfxCmd.Play(DemonFlameSfx);
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
        }

        // Beat 4: Colossal thunderbolt hard-cut revealing the full rainstorm & Phase 2 Nagato!
        if (!_firedThunderClimax && _age >= ThunderClimaxTime)
        {
            _firedThunderClimax = true;
            SfxCmd.Play(LightningClapSfx);
            NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
            if (GodotObject.IsInstanceValid(_spineVisuals))
                _spineVisuals!.Modulate = Colors.White;
            _boss.SetKamuiDarknessEyeFlare(0f);
            _climaxReached.TrySetResult();
        }

        UpdateVisuals();

        if (_age >= TotalDuration)
            FinishAndClean();
    }

    private void UpdateVisuals()
    {
        Vector2 size = Size.X > 1f ? Size : new Vector2(1920f, 1080f);

        // 1. Cinema letterbox bars
        float barIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(_age / 0.34f, 0f, 1f));
        float barOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 2.95f) / 0.48f, 0f, 1f));
        float barH = 74f * barIn * barOut;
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

        // 2. Back & front blackout choreography:
        //    - Stage 1-2 [0..1.84]: both back & front plunge full pitch dark while cut-in plays on top
        //    - Stage 3 [1.84..2.64]: front blackout vanishes while BACK blackout stays 0.96 opaque!
        //      Nagato's Spine is darkened to silhouette so ONLY her blazing crimson eyes & black flames burn in the dark!
        //    - Stage 4 [2.64+]: lightning flash clears back blackout straight into the torrential storm!
        float darkIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(_age / 0.46f, 0f, 1f));
        float backAlpha = _age < ThunderClimaxTime
            ? darkIn * 0.96f
            : (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - ThunderClimaxTime) / 0.20f, 0f, 1f))) * 0.96f;

        float frontAlpha = _age < SpineDarkRevealTime
            ? darkIn * 0.95f
            : (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - SpineDarkRevealTime) / 0.14f, 0f, 1f))) * 0.95f;

        if (GodotObject.IsInstanceValid(_backBlackout))
            _backBlackout!.Color = new Color(0.01f, 0.008f, 0.02f, backAlpha);
        if (_frontBlackout != null)
            _frontBlackout.Color = new Color(0.01f, 0.008f, 0.02f, frontAlpha);

        // Darken Nagato's Spine into a menacing silhouette during Stage 3 so crimson eyes & black flames pop
        if (GodotObject.IsInstanceValid(_spineVisuals) && _age >= SpineDarkRevealTime && _age < ThunderClimaxTime)
        {
            float silT = Mathf.Clamp((_age - SpineDarkRevealTime) / 0.25f, 0f, 1f);
            float tintVal = Mathf.Lerp(0.18f, 0.34f, silT);
            _spineVisuals!.Modulate = new Color(tintVal * 1.05f, tintVal * 0.88f, tintVal * 1.12f, 1f);
            _boss.SetKamuiDarknessEyeFlare(Mathf.Lerp(1f, 0.82f, silT));
        }

        // 3. Stage 2 Close-Up Cut-In (crimson eyes ignite FIRST in darkness, then face illuminates inside ink slash)
        if (_cutInRect != null && _cutInMaterial != null)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - CutInStart) / 0.22f, 0f, 1f));
            float slashOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.68f) / 0.18f, 0f, 1f));
            float faceLight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.78f) / 0.36f, 0f, 1f));
            float eyeBoost = 0.85f + 1.55f * Mathf.Exp(-Mathf.Pow((_age - 0.70f) / 0.18f, 2f));
            _cutInZoom = Mathf.Lerp(1.01f, 1.09f, Mathf.Clamp((_age - CutInStart) / 1.35f, 0f, 1f));

            bool visible = _age >= CutInStart && slashOut < 0.995f;
            _cutInRect.Modulate = new Color(1f, 1f, 1f, visible ? 1f : 0f);
            _cutInMaterial.SetShaderParameter("elapsed", _age);
            _cutInMaterial.SetShaderParameter("reveal", reveal);
            _cutInMaterial.SetShaderParameter("face_light", faceLight);
            _cutInMaterial.SetShaderParameter("eye_boost", eyeBoost);
            _cutInMaterial.SetShaderParameter("slash_out", slashOut);
            _cutInMaterial.SetShaderParameter("zoom", _cutInZoom);

            // Sharp anime horizontal crimson eye-glint flare right at EyeFlareTime
            float flarePulse = Mathf.Exp(-Mathf.Pow((_age - 0.72f) / 0.14f, 2f));
            _eyeFlareAlpha = visible ? flarePulse * (1f - slashOut) : 0f;
            _eyeFlareWidth = Mathf.Lerp(40f, 240f, flarePulse);
            _eyeFlareLayer?.QueueRedraw();
        }

        // 4. Dramatic quote under the cut-in [0.76..1.80]
        if (_quoteLabel != null)
        {
            float qIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 0.76f) / 0.24f, 0f, 1f));
            float qOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 1.62f) / 0.22f, 0f, 1f));
            _quoteLabel.Position = new Vector2(size.X * 0.10f, size.Y * 0.80f + (1f - qIn) * 10f);
            _quoteLabel.Size = new Vector2(size.X * 0.80f, 62f);
            _quoteLabel.Modulate = new Color(1f, 1f, 1f, qIn * qOut);
        }

        // 5. Stage 4 Climax Forked Thunderbolt & Blinding Impact Flash [2.64..3.35]
        float climaxAge = _age - ThunderClimaxTime;
        if (climaxAge >= 0f)
        {
            // Sharp 2-frame white-silver impact crest decaying smoothly into the storm
            float flashA = climaxAge < 0.055f
                ? Mathf.Lerp(0.96f, 0.88f, climaxAge / 0.055f)
                : Mathf.Exp(-(climaxAge - 0.055f) * 6.8f) * 0.85f;
            if (_flashOverlay != null)
                _flashOverlay.Color = new Color(0.90f, 0.95f, 1f, Mathf.Clamp(flashA, 0f, 0.96f));

            float boltA = Mathf.Exp(-climaxAge * 4.8f);
            if (_climaxBoltLayer != null)
            {
                _climaxBoltLayer.Scale = size / new Vector2(1920f, 1080f);
                _climaxBoltLayer.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(boltA, 0f, 1f));
            }
        }

        // 6. Phase 2 Title Reveal right after the thunderclap [2.68..3.42]
        if (_bannerLabel != null)
        {
            float tIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 2.68f) / 0.22f, 0f, 1f));
            float tOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_age - 3.12f) / 0.32f, 0f, 1f));
            _bannerLabel.Position = new Vector2(size.X * 0.12f, size.Y * 0.14f + (1f - tIn) * 12f);
            _bannerLabel.Size = new Vector2(size.X * 0.76f, 76f);
            _bannerLabel.Modulate = new Color(1f, 1f, 1f, tIn * tOut);
        }
    }

    private void DrawCutInEyeFlares()
    {
        if (_eyeFlareAlpha <= 0.01f || _eyeFlareLayer == null)
            return;

        Vector2 size = Size.X > 1f ? Size : new Vector2(1920f, 1080f);
        // Match KeepAspectCovered (1920x1080) + shader push-in zoom so flares stay pixel-locked on 16:9, 21:9, and 16:10
        float coverScale = Math.Max(size.X / 1920f, size.Y / 1080f);
        Vector2 drawnSize = new Vector2(1920f, 1080f) * coverScale;
        Vector2 drawnOrigin = (size - drawnSize) * 0.5f;

        foreach (Vector2 uv in new[] { CutInLeftEyeUv, CutInRightEyeUv })
        {
            Vector2 zoomedUv = (uv - new Vector2(0.5f, 0.5f)) * _cutInZoom + new Vector2(0.5f, 0.5f);
            Vector2 pos = drawnOrigin + new Vector2(zoomedUv.X * drawnSize.X, zoomedUv.Y * drawnSize.Y);

            _eyeFlareLayer.DrawCircle(pos, 32f, new Color(1f, 0.10f, 0.26f, 0.42f * _eyeFlareAlpha));
            _eyeFlareLayer.DrawCircle(pos, 11f, new Color(1f, 0.85f, 0.88f, 0.90f * _eyeFlareAlpha));
            // Razor horizontal anime glint beams
            _eyeFlareLayer.DrawLine(pos + new Vector2(-_eyeFlareWidth, 0f), pos + new Vector2(_eyeFlareWidth, 0f),
                new Color(1f, 0.14f, 0.30f, 0.75f * _eyeFlareAlpha), 7f, true);
            _eyeFlareLayer.DrawLine(pos + new Vector2(-_eyeFlareWidth * 0.65f, 0f), pos + new Vector2(_eyeFlareWidth * 0.65f, 0f),
                new Color(1f, 0.92f, 0.94f, 0.96f * _eyeFlareAlpha), 2.5f, true);
            // Vertical cross starlight sparkle
            _eyeFlareLayer.DrawLine(pos + new Vector2(0f, -44f), pos + new Vector2(0f, 44f),
                new Color(1f, 0.76f, 0.82f, 0.75f * _eyeFlareAlpha), 2.2f, true);
        }
    }

    private void BuildClimaxThunderbolt()
    {
        if (_climaxBoltLayer == null)
            return;

        var rng = new RandomNumberGenerator();
        rng.Seed = 0x4E414741; // Deterministic heroic shape for the climax strike
        Vector2[] mainBolt = BuildBolt(rng, new Vector2(1320f, 0f), new Vector2(1240f, 760f), 4, 64f);
        Vector2[] branchA = BuildBolt(rng, mainBolt[5], mainBolt[5] + new Vector2(-280f, 240f), 3, 28f);
        Vector2[] branchB = BuildBolt(rng, mainBolt[9], mainBolt[9] + new Vector2(240f, 210f), 3, 24f);
        Vector2[] leftBolt = BuildBolt(rng, new Vector2(460f, 0f), new Vector2(390f, 540f), 4, 48f);

        AddBoltLines(mainBolt, 1.25f);
        AddBoltLines(branchA, 0.65f);
        AddBoltLines(branchB, 0.60f);
        AddBoltLines(leftBolt, 0.75f);
    }

    private static Vector2[] BuildBolt(RandomNumberGenerator rng, Vector2 a, Vector2 b, int gens, float jitter)
    {
        var pts = new List<Vector2> { a, b };
        float disp = jitter;
        for (int g = 0; g < gens; g++)
        {
            var next = new List<Vector2>(pts.Count * 2 - 1);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 p0 = pts[i];
                Vector2 p1 = pts[i + 1];
                Vector2 mid = (p0 + p1) * 0.5f + (p1 - p0).Normalized().Orthogonal() * rng.RandfRange(-disp, disp);
                next.Add(p0);
                next.Add(mid);
            }
            next.Add(pts[^1]);
            pts = next;
            disp *= 0.55f;
        }
        return pts.ToArray();
    }

    private void AddBoltLines(Vector2[] pts, float weight)
    {
        var taper = new Curve();
        taper.AddPoint(new Vector2(0f, 1f));
        taper.AddPoint(new Vector2(0.6f, 0.76f));
        taper.AddPoint(new Vector2(1f, 0.12f));

        (float w, Color c)[] passes =
        [
            (30f * weight, new Color(0.45f, 0.70f, 1f, 0.28f * weight)),
            (11f * weight, new Color(0.75f, 0.88f, 1f, 0.65f * weight)),
            (3.4f * weight, new Color(1f, 1f, 1f, 1f))
        ];

        foreach (var (w, c) in passes)
        {
            _climaxBoltLayer!.AddChild(new Line2D
            {
                Points = pts,
                Width = w,
                WidthCurve = taper,
                DefaultColor = c,
                UseParentMaterial = true,
                Antialiased = true,
                JointMode = Line2D.LineJointMode.Round
            });
        }
    }

    private void RestoreState()
    {
        if (_restored)
            return;
        _restored = true;
        if (GodotObject.IsInstanceValid(_spineVisuals))
            _spineVisuals!.Modulate = Colors.White;
        _boss.SetKamuiDarknessEyeFlare(0f);
        if (GodotObject.IsInstanceValid(_backBlackout) && !_backBlackout!.IsQueuedForDeletion())
            _backBlackout.QueueFree();
    }

    private void FinishAndClean()
    {
        RestoreState();
        _climaxReached.TrySetResult();
        _finished.TrySetResult();
        if (!IsQueuedForDeletion())
            QueueFree();
    }

    public override void _ExitTree()
    {
        RestoreState();
        _climaxReached.TrySetResult();
        _finished.TrySetResult();
    }
}
