using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Next-gen multi-stage Iaido VFX orchestrator for Nagato's card "居合" (Iai):
/// 1. Atmospheric twilight dim + time-dilated sakura petals erupting into a slash hurricane
/// 2. 5-pose closed-eye Nagato cut-in with directional motion blur, spectral afterimages, and radial speed lines
/// 3. 4-stage procedural GPU FBM volumetric katana blade arcs + enemy hit-sparks + persistent spatial cut scars
/// 4. Climax 2-frame sumi-ink/negative Impact Frame + true hint_screen_texture spatial screen split & RGB aberration
/// 5. Preserved top-to-bottom brush-wipe closing calligraphy verse + delayed detonation shockwave on CommitImpact()
/// </summary>
public partial class NIaiSakuraVfx : Node2D
{
	public const string ScenePath = "res://NagatoSpire2/scenes/vfx/nagato_iai_sakura.tscn";
	public const string BladeArcShaderPath = "res://NagatoSpire2/shaders/vfx/iai_blade_arc.gdshader";
	public const string ScreenSliceShaderPath = "res://NagatoSpire2/shaders/vfx/iai_screen_slice.gdshader";
	public const string VerseATexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_verse_a.png";
	public const string VerseBTexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_verse_b.png";
	public const string CaptionShaderPath = "res://NagatoSpire2/shaders/vfx/iai_caption_brush.gdshader";

	public const int AmbientPetalCount = 220;
	public const float Slash1Time = 0.48f;
	public const float Slash2Time = 0.58f;
	public const float Slash3Time = 0.68f;
	public const float ClimaxCutTime = 0.81f;
	public const float CaptionStart = 0.92f;
	public const float CaptionRevealDuration = 0.44f;
	public const float DamageTime = 1.38f;
	public const float CaptionDissolveDelay = 0.14f;
	public const float CaptionDissolveDuration = 0.88f;
	public const float AfterglowDuration = 1.15f;
	public const float CutAxisAngle = -0.30f;

	private static readonly Color Sakura = new(1f, 0.56f, 0.74f);
	private static readonly Color Crimson = new(1f, 0.20f, 0.44f);
	private static readonly Color Ivory = new(1f, 0.97f, 0.91f);
	private static readonly Color Gold = new(1f, 0.80f, 0.36f);
	private static readonly Vector2[] QuadUvs = [new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)];

	private readonly record struct SlashStageSpec(
		float StartTime,
		float Duration,
		Vector2 ViewportCenter,
		float EnemyBlend,
		float SizeRatio,
		Vector2 Scale,
		float Rotation,
		float ArcRadius,
		float ArcThickness,
		float ArcSpan,
		float Brightness,
		float InkFringe,
		Color CoreColor,
		Color BladeColor,
		float ScarAngle,
		float Seed);

	private static readonly SlashStageSpec[] SlashStages =
	[
		// Stage 1: Sweeping initial sakura draw cleave
		new(Slash1Time, 0.26f, new Vector2(0.36f, 0.51f), 0.35f, 0.94f, new Vector2(1.34f, 0.56f), -0.42f,
			0.70f, 0.17f, 3.25f, 1.95f, 0.52f,
			new Color(1.0f, 0.98f, 0.95f), new Color(1.0f, 0.34f, 0.60f), -0.44f, 1.1f),

		// Stage 2: Counter-diagonal cross-cut (reverse kesa)
		new(Slash2Time, 0.24f, new Vector2(0.41f, 0.46f), 0.42f, 0.88f, new Vector2(1.26f, 0.52f), 2.52f,
			0.68f, 0.16f, 3.10f, 2.05f, 0.60f,
			new Color(1.0f, 0.96f, 0.94f), new Color(1.0f, 0.20f, 0.48f), 0.58f, 2.7f),

		// Stage 3: Blistering near-horizontal ichimonji cleave
		new(Slash3Time, 0.24f, new Vector2(0.38f, 0.54f), 0.45f, 1.02f, new Vector2(1.48f, 0.38f), 0.08f,
			0.72f, 0.15f, 3.35f, 2.15f, 0.58f,
			new Color(1.0f, 0.99f, 0.90f), new Color(1.0f, 0.46f, 0.70f), 0.06f, 4.3f),

		// Stage 4: Monumental Climax Dimensional Judgement Cut!
		new(ClimaxCutTime, 0.36f, new Vector2(0.46f, 0.48f), 0.25f, 1.24f, new Vector2(1.40f, 0.62f), -2.84f,
			0.72f, 0.21f, 3.65f, 2.40f, 0.82f,
			new Color(1.0f, 0.99f, 0.97f), new Color(1.0f, 0.14f, 0.42f), CutAxisAngle, 7.9f)
	];

	private readonly TaskCompletionSource _cutFinished = new();
	private NIaiCinematicLayer? _cinematic;
	private readonly Node2D?[] _bladeArcNodes = new Node2D?[4];
	private readonly ShaderMaterial?[] _bladeArcMaterials = new ShaderMaterial?[4];
	private Node2D? _combatFxSurface;
	private Node2D? _screenSliceSurface;
	private ShaderMaterial? _screenSliceMaterial;
	private Node2D? _letterboxSurface;
	private Node2D? _captionSurface;
	private ShaderMaterial? _captionMaterial;

	private Vector2 _caster;
	private Vector2[] _targets = [];
	private float _age;
	private float _speed = 1f;
	private bool _initialized;
	private int _firedSlashCount;
	private bool _impactCommitted;

	public event Action<int>? SlashStageTriggered;
	public Func<bool>? IsCombatActive { get; set; }

	[Export] public Shader? BladeArcShader { get; set; }
	[Export] public Shader? ScreenSliceShader { get; set; }
	[Export] public Shader? CharacterFxShader { get; set; }
	[Export] public Shader? SpeedLinesShader { get; set; }
	[Export] public Shader? CaptionWipeShader { get; set; }

	[Export] public Texture2D? Pose0Portrait { get; set; }
	[Export] public Texture2D? Pose1Portrait { get; set; }
	[Export] public Texture2D? Pose2Portrait { get; set; }
	[Export] public Texture2D? Pose3Portrait { get; set; }
	[Export] public Texture2D? Pose4Portrait { get; set; }
	[Export] public Texture2D? VerseA { get; set; }
	[Export] public Texture2D? VerseB { get; set; }
	public int VerseIndex { get; set; }

	public void Initialize(Vector2 caster, IEnumerable<Vector2> targets, float speed = 1f)
	{
		_caster = ToLocal(caster);
		UpdateTargets(targets);
		_speed = speed;
		_initialized = true;
	}

	public void UpdateTargets(IEnumerable<Vector2> targets) => _targets = targets.Select(ToLocal).ToArray();

	public Task WaitForCutAsync() => _cutFinished.Task;

	public void CommitImpact()
	{
		if (_impactCommitted || !IsInsideTree() || IsQueuedForDeletion())
			return;
		_impactCommitted = true;
		_age = DamageTime;
	}

	// Abort cleanly if the attack was cancelled or targets vanished before impact.
	public void Finish()
	{
		if (!_impactCommitted && !IsQueuedForDeletion())
			QueueFree();
	}

	public override void _Ready()
	{
		// Layer 1: 5-Pose Nagato closed-eye cut-in + spectral afterimages + radial speed lines
		_cinematic = new NIaiCinematicLayer
		{
			Name = "NagatoIaidoCinematic",
			CharacterFxShader = CharacterFxShader,
			SpeedLinesShader = SpeedLinesShader
		};
		_cinematic.Configure(Pose0Portrait, Pose1Portrait, Pose2Portrait, Pose3Portrait, Pose4Portrait);
		AddChild(_cinematic);

		// Layer 2: 4-Stage Procedural GPU FBM Volumetric Blade Arcs
		for (int i = 0; i < SlashStages.Length; i++)
		{
			int stageIndex = i;
			ShaderMaterial? mat = BladeArcShader is null ? null : new ShaderMaterial { Shader = BladeArcShader };
			_bladeArcMaterials[i] = mat;
			Node2D arcNode = new() { Name = $"IaidoBladeArc_{i}", Material = mat };
			arcNode.Draw += () => DrawBladeArc(stageIndex);
			_bladeArcNodes[i] = arcNode;
			AddChild(arcNode);
		}

		// Layer 3: Additive Enemy Hit-Sparks, Persistent Spatial Cut Scars & Delayed Detonation Burst
		_combatFxSurface = new Node2D
		{
			Name = "IaidoSparksAndScars",
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
		};
		_combatFxSurface.Draw += DrawCombatFx;
		AddChild(_combatFxSurface);

		// Layer 4: Full-screen hint_screen_texture Climax Impact Frame + Spatial Shear Split + Detonation Shockwave
		if (ScreenSliceShader is not null)
		{
			_screenSliceMaterial = new ShaderMaterial { Shader = ScreenSliceShader };
			_screenSliceSurface = new Node2D
			{
				Name = "IaidoScreenSlicePostProcess",
				Material = _screenSliceMaterial
			};
			_screenSliceSurface.Draw += DrawScreenSlice;
			AddChild(_screenSliceSurface);
		}

		// Layer 5: Sleek Cinema Letterbox Bars (topmost clean frame)
		_letterboxSurface = new Node2D { Name = "IaidoCinemaLetterbox" };
		_letterboxSurface.Draw += DrawLetterbox;
		AddChild(_letterboxSurface);

		// Layer 6: Preserved Brush-Wipe Closing Calligraphy Verse (razor-sharp on top!)
		_captionMaterial = CaptionWipeShader is null ? null : new ShaderMaterial { Shader = CaptionWipeShader };
		_captionSurface = new Node2D
		{
			Name = "WholeVerseBrushWipe",
			Material = _captionMaterial
		};
		_captionSurface.Draw += DrawVerse;
		AddChild(_captionSurface);
	}

	public override void _Process(double delta)
	{
		if (!_initialized)
			return;
		if (!_impactCommitted && IsCombatActive?.Invoke() == false)
		{
			QueueFree();
			_cutFinished.TrySetResult();
			return;
		}

		_age += (float)delta * _speed;

		// Fire escalating audio + screen-shake cues for all 4 slash stages deterministically
		while (_firedSlashCount < SlashStages.Length && _age >= SlashStages[_firedSlashCount].StartTime)
		{
			int stage = _firedSlashCount;
			_firedSlashCount++;
			// Ensure the climax impact frame & split always get rendered even on a slow frame
			if (stage == SlashStages.Length - 1)
				_age = Math.Min(_age, ClimaxCutTime + 0.010f);
			SlashStageTriggered?.Invoke(stage);
		}

		if (!_impactCommitted && _age >= DamageTime)
		{
			// Release damage deterministically from the exact same animation clock (no timer drift in FastMode)
			_age = DamageTime;
			_cutFinished.TrySetResult();
		}

		if (_impactCommitted && _age >= DamageTime + AfterglowDuration)
		{
			QueueFree();
			return;
		}

		UpdateCaptionUniforms();
		UpdateScreenSliceUniforms();

		QueueRedraw();
		_cinematic?.SetTime(_age);
		for (int i = 0; i < _bladeArcNodes.Length; i++)
			_bladeArcNodes[i]?.QueueRedraw();
		_combatFxSurface?.QueueRedraw();
		_screenSliceSurface?.QueueRedraw();
		_letterboxSurface?.QueueRedraw();
		_captionSurface?.QueueRedraw();
	}

	public override void _ExitTree() => _cutFinished.TrySetResult();

	private Vector2 ComputeEnemyCentroidScreenUv(Vector2 viewport)
	{
		if (_targets.Length == 0 || viewport.X <= 1f || viewport.Y <= 1f)
			return new Vector2(0.42f, 0.50f);

		Transform2D localToScreen = GetGlobalTransformWithCanvas();
		Vector2 sum = Vector2.Zero;
		for (int i = 0; i < _targets.Length; i++)
			sum += localToScreen * _targets[i];
		Vector2 uv = (sum / _targets.Length) / viewport;
		return new Vector2(Mathf.Clamp(uv.X, 0.16f, 0.84f), Mathf.Clamp(uv.Y, 0.24f, 0.76f));
	}

	private bool IsScreenSliceActive(
		out float splitAmount,
		out float aberration,
		out float impactFlash,
		out float invertMix,
		out float riftGlow,
		out float shockProgress,
		out float shockStrength)
	{
		splitAmount = 0f;
		aberration = 0f;
		impactFlash = 0f;
		invertMix = 0f;
		riftGlow = 0f;
		shockProgress = 0f;
		shockStrength = 0f;

		if (_age < ClimaxCutTime - 0.004f)
			return false;

		float ct = _age - ClimaxCutTime;

		// 1. 2-Frame High-Contrast Sumi-Ink / Negative Anime Impact Frame (0..62 ms after Climax Cut)
		if (ct >= 0f && ct < 0.068f)
		{
			impactFlash = ct < 0.036f ? 0.94f : (1f - (ct - 0.036f) / 0.032f) * 0.75f;
			invertMix = ct < 0.026f ? 0.85f : 0.12f;
		}

		// 2. True Screen-Space Spatial Shear Split across the diagonal cut axis
		if (!_impactCommitted)
		{
			float open = EaseOutCubic(Mathf.Clamp(ct / 0.065f, 0f, 1f));
			float settle = Mathf.Lerp(0.044f, 0.024f, EaseOutCubic(Mathf.Clamp((ct - 0.065f) / 0.26f, 0f, 1f)));
			splitAmount = open * settle;
			aberration = Mathf.Lerp(0.020f, 0.0055f, EaseOutCubic(Mathf.Clamp(ct / 0.24f, 0f, 1f)));
			riftGlow = open * Mathf.Lerp(1.0f, 0.68f, EaseOutCubic(Mathf.Clamp(ct / 0.30f, 0f, 1f)));
		}
		else
		{
			// Delayed Detonation: spatial split violently SNAPS SHUT while radial shockwave erupts!
			float dt = _age - DamageTime;
			float snapBack = 1f - EaseOutCubic(Mathf.Clamp(dt / 0.095f, 0f, 1f));
			splitAmount = 0.024f * snapBack;

			float detAberration = (1f - EaseOutCubic(Mathf.Clamp(dt / 0.28f, 0f, 1f))) * 0.024f;
			aberration = detAberration;

			// Brief 1-frame white detonation flash right at impact release
			if (dt < 0.042f)
			{
				impactFlash = (1f - dt / 0.042f) * 0.62f;
				invertMix = 0.0f;
			}

			riftGlow = (1f - EaseOutCubic(Mathf.Clamp(dt / 0.22f, 0f, 1f))) * 1.15f;

			// Radial refractive detonation shockwave rippling outward from enemy formation!
			if (dt >= 0f && dt < 0.48f)
			{
				shockProgress = EaseOutQuad(dt / 0.48f);
				shockStrength = (1f - shockProgress) * 0.032f;
			}
		}

		return splitAmount > 0.0002f || aberration > 0.0002f || impactFlash > 0.001f ||
			riftGlow > 0.001f || shockStrength > 0.0002f;
	}

	private void UpdateScreenSliceUniforms()
	{
		if (_screenSliceMaterial is null)
			return;

		if (!IsScreenSliceActive(
			out float splitAmount,
			out float aberration,
			out float impactFlash,
			out float invertMix,
			out float riftGlow,
			out float shockProgress,
			out float shockStrength))
			return;

		Vector2 viewport = GetViewportRect().Size;
		Vector2 enemyUv = ComputeEnemyCentroidScreenUv(viewport);

		_screenSliceMaterial.SetShaderParameter("dim_amount", 0.0f);
		_screenSliceMaterial.SetShaderParameter("letterbox", 0.0f);
		_screenSliceMaterial.SetShaderParameter("cut_origin", enemyUv.Lerp(new Vector2(0.46f, 0.49f), 0.55f));
		_screenSliceMaterial.SetShaderParameter("cut_angle", CutAxisAngle);
		_screenSliceMaterial.SetShaderParameter("split_amount", splitAmount);
		_screenSliceMaterial.SetShaderParameter("aberration", aberration);
		_screenSliceMaterial.SetShaderParameter("impact_flash", impactFlash);
		_screenSliceMaterial.SetShaderParameter("invert_mix", invertMix);
		_screenSliceMaterial.SetShaderParameter("rift_glow", riftGlow);
		_screenSliceMaterial.SetShaderParameter("shockwave_progress", shockProgress);
		_screenSliceMaterial.SetShaderParameter("shockwave_strength", shockStrength);
		_screenSliceMaterial.SetShaderParameter("shockwave_center", enemyUv);
	}

	private void UpdateCaptionUniforms()
	{
		if (_captionMaterial is null)
			return;
		float reveal = Mathf.Clamp((_age - CaptionStart) / CaptionRevealDuration, 0f, 1f);
		float full = CaptionStart + CaptionRevealDuration;
		float glow = Smooth(full - 0.08f, full + 0.14f, _age) *
			(1f - Smooth(full + 0.24f, full + 0.72f, _age));
		float dissolve = Mathf.Clamp((_age - DamageTime - CaptionDissolveDelay) / CaptionDissolveDuration, 0f, 1f);
		_captionMaterial.SetShaderParameter("reveal", reveal);
		_captionMaterial.SetShaderParameter("glow", glow);
		_captionMaterial.SetShaderParameter("dissolve", dissolve);
	}

	public override void _Draw()
	{
		if (!_initialized || _targets.Length == 0)
			return;

		float fade = Envelope();
		Transform2D screenToLocal = GetGlobalTransformWithCanvas().AffineInverse();
		Vector2 size = GetViewportRect().Size;
		float unit = size.Y / 1080f;

		DrawSetTransformMatrix(screenToLocal);

		// Deep twilight sumi-indigo backdrop intensifying subtly across the 4-stage flurry
		float dimAlpha = fade * (0.28f + 0.14f * Smooth(Slash1Time, ClimaxCutTime, _age));
		DrawRect(new Rect2(Vector2.Zero, size), new Color(0.042f, 0.020f, 0.072f, dimAlpha));

		// Viewport-space sakura petals: eerie slow-motion anticipation -> violent slash hurricane!
		float gust1 = Math.Max(0f, _age - Slash1Time);
		float gust4 = Math.Max(0f, _age - ClimaxCutTime);
		float detBlast = _impactCommitted ? Math.Max(0f, _age - DamageTime) : 0f;

		for (int i = 0; i < AmbientPetalCount; i++)
		{
			float seed = i * 2.399963f;
			float slowTravel = Math.Min(_age, Slash1Time) * (42f + Noise(i + 12) * 38f);
			float fastDrift = gust1 * (135f + Noise(i + 25) * 140f);
			float hurricane = gust4 * gust4 * (290f + Noise(i + 41) * 360f);
			float blast = detBlast * (340f + Noise(i + 58) * 320f);

			float px = Noise(i) * size.X + Mathf.Sin(seed + _age * 1.8f) * 30f * unit
				- (fastDrift * 0.85f + hurricane * 1.15f + blast * 0.75f) * unit;
			float py = Noise(i + 67) * (size.Y + 120f) + (slowTravel + fastDrift * 0.25f - hurricane * 0.30f) * unit;

			Vector2 p = new(
				Mathf.PosMod(px + 60f, size.X + 120f) - 60f,
				Mathf.PosMod(py + 60f, size.Y + 120f) - 60f);

			float petalFade = fade * Mathf.Clamp(_age * 5f - Noise(i + 90) * 0.55f, 0f, 1f);
			Color tint = (i % 5 == 0 ? Crimson : Sakura).Lerp(Ivory, Noise(i + 101) * 0.36f);
			float radius = (4.5f + Noise(i + 34) * 9.5f) * unit;
			float spin = seed + _age * (1.2f + Noise(i + 8) * 1.4f) + gust4 * 9f;

			DrawPetal(this, p, radius, spin, new Color(tint, petalFade * 0.88f));

			// High-speed motion streaks on petals caught in the slash hurricane
			if (gust1 > 0.02f && i % 3 == 0)
			{
				float streakLen = Math.Min(46f, (gust1 * 28f + gust4 * 85f)) * unit;
				Vector2 trailDir = new Vector2(-0.93f, 0.36f).Normalized();
				DrawLine(p, p - trailDir * streakLen, new Color(tint, petalFade * 0.24f), 1.4f * unit, true);
			}
		}

		// Delayed detonation sakura explosion bursting outward from every cut target
		if (_impactCommitted)
		{
			DrawSetTransformMatrix(Transform2D.Identity);
			float t = _age - DamageTime;
			float alpha = Mathf.Pow(Math.Max(0f, 1f - t / AfterglowDuration), 1.65f);
			foreach (Vector2 target in _targets)
			{
				for (int i = 0; i < 26; i++)
				{
					float angle = i * 2.399963f + Noise(i + 300) * 0.6f;
					float dist = (90f + Noise(i + 9) * 230f) * Mathf.Sqrt(t);
					Vector2 pos = target + Vector2.FromAngle(angle) * dist + new Vector2(-t * 95f, t * t * 130f);
					Color c = (i % 4 == 0 ? Crimson : Sakura).Lerp(Ivory, Noise(i + 330) * 0.35f);
					DrawPetal(this, pos, 5f + Noise(i + 6) * 7.5f, angle + t * 7.5f, new Color(c, alpha));
				}
			}
			return;
		}

		DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawBladeArc(int stageIndex)
	{
		Node2D? node = _bladeArcNodes[stageIndex];
		ShaderMaterial? mat = _bladeArcMaterials[stageIndex];
		if (node is null || mat is null || !_initialized || _targets.Length == 0)
			return;

		SlashStageSpec spec = SlashStages[stageIndex];
		float t = _age - spec.StartTime;
		if (t < 0f || t >= spec.Duration)
			return;

		float p = t / spec.Duration;
		// Snap violently across the arc in the first ~28% of duration, then trail & dry-brush erode!
		float head = Mathf.Lerp(0.12f, 1.22f, EaseOutCubic(Mathf.Clamp(p / 0.32f, 0f, 1f)));
		float tail = Mathf.Lerp(0.0f, 1.12f, EaseInQuad(Mathf.Clamp((p - 0.14f) / 0.86f, 0f, 1f)));
		float erosion = Smooth(0.24f, 0.96f, p);
		float alpha = Smooth(0.0f, 0.06f, p) * (1f - Smooth(0.74f, 1.0f, p));

		mat.SetShaderParameter("head_progress", head);
		mat.SetShaderParameter("tail_progress", tail);
		mat.SetShaderParameter("erosion", erosion);
		mat.SetShaderParameter("arc_radius", spec.ArcRadius);
		mat.SetShaderParameter("arc_thickness", spec.ArcThickness);
		mat.SetShaderParameter("arc_span", spec.ArcSpan);
		mat.SetShaderParameter("seed", spec.Seed);
		mat.SetShaderParameter("brightness", spec.Brightness);
		mat.SetShaderParameter("ink_fringe", spec.InkFringe);
		mat.SetShaderParameter("core_color", spec.CoreColor);
		mat.SetShaderParameter("blade_color", spec.BladeColor);
		mat.SetShaderParameter("ink_color", new Color(0.10f, 0.015f, 0.06f, 1f));

		Vector2 viewport = GetViewportRect().Size;
		Vector2 enemyScreen = ComputeEnemyCentroidScreenUv(viewport) * viewport;
		Vector2 baseScreen = spec.ViewportCenter * viewport;
		Vector2 center = baseScreen.Lerp(enemyScreen, spec.EnemyBlend);
		float halfSide = viewport.Y * spec.SizeRatio * 0.5f;

		Transform2D screenToLocal = node.GetGlobalTransformWithCanvas().AffineInverse();
		Transform2D arcTransform = new(spec.Rotation, spec.Scale, 0f, center);

		node.DrawSetTransformMatrix(screenToLocal * arcTransform);
		Vector2[] pts =
		[
			new(-halfSide, -halfSide),
			new(halfSide, -halfSide),
			new(halfSide, halfSide),
			new(-halfSide, halfSide)
		];
		Color tint = new(1f, 1f, 1f, alpha);
		node.DrawPolygon(pts, [tint, tint, tint, tint], QuadUvs);
		node.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawCombatFx()
	{
		if (_combatFxSurface is null || !_initialized || _targets.Length == 0)
			return;

		Node2D canvas = _combatFxSurface;
		float unit = GetViewportRect().Size.Y / 1080f;

		// 1. Per-Stage Slash Impact Sparks + Persistent Glowing Spatial Cut Scars on every enemy!
		for (int s = 0; s < SlashStages.Length; s++)
		{
			SlashStageSpec spec = SlashStages[s];
			float st = _age - spec.StartTime;
			if (st < 0f)
				continue;

			bool isClimax = s == SlashStages.Length - 1;
			float scarFade = _impactCommitted
				? 1f - EaseOutCubic(Mathf.Clamp((_age - DamageTime) / 0.24f, 0f, 1f))
				: 1f;

			// Rising energy tremor right before delayed detonation!
			float pulse = !_impactCommitted && _age > ClimaxCutTime
				? 1f + 0.35f * Mathf.Sin((_age - ClimaxCutTime) * 42f + s * 1.7f)
				: 1f;

			Vector2 dir = Vector2.FromAngle(spec.ScarAngle);
			Vector2 perp = new(-dir.Y, dir.X);

			for (int ti = 0; ti < _targets.Length; ti++)
			{
				Vector2 target = _targets[ti];
				// Offset each scar slightly so all 4 cuts carve a vivid intersecting lattice across each enemy
				Vector2 scarCenter = target + perp * ((s - 1.5f) * 14f * unit);

				// Lingering spatial cut scar (grows instantaneously on slash hit, vibrates until detonation!)
				if (scarFade > 0.005f)
				{
					float open = EaseOutCubic(Mathf.Clamp(st / 0.055f, 0f, 1f));
					float halfLen = (isClimax ? 185f : 115f + s * 12f) * unit * open;
					float jitter = (!_impactCommitted && _age > ClimaxCutTime + 0.08f)
						? (Noise((int)(_age * 60f) + ti * 13 + s * 7) - 0.5f) * 3.5f * unit
						: 0f;
					Vector2 a = scarCenter - dir * halfLen + perp * jitter;
					Vector2 b = scarCenter + dir * halfLen + perp * jitter;

					float scarAlpha = scarFade * (isClimax ? 0.96f : 0.72f);
					canvas.DrawLine(a, b, new Color(Crimson, scarAlpha * 0.35f * pulse), (isClimax ? 18f : 11f) * unit, true);
					canvas.DrawLine(a, b, new Color(Sakura, scarAlpha * 0.62f * pulse), (isClimax ? 6.5f : 4.2f) * unit, true);
					canvas.DrawLine(a, b, new Color(Ivory, scarAlpha * 0.98f), (isClimax ? 2.4f : 1.5f) * unit, true);
				}

				// Directional hit-spark spray erupting on the instant each slash connects (0..0.34s)
				float sparkDur = isClimax ? 0.42f : 0.28f;
				if (st < sparkDur)
				{
					float sp = st / sparkDur;
					float flash = Mathf.Pow(1f - sp, 2.2f);
					DrawStar(canvas, scarCenter, (isClimax ? 82f : 46f) * unit * (0.5f + sp * 0.8f), flash * (isClimax ? 1.0f : 0.80f));

					int sparkCount = isClimax ? 22 : 12;
					for (int k = 0; k < sparkCount; k++)
					{
						int seed = s * 100 + ti * 31 + k;
						float spread = (Noise(seed) - 0.5f) * 1.65f;
						float side = (k % 2 == 0) ? 1f : -1f;
						Vector2 sDir = (dir * side).Rotated(spread);
						float dist = (55f + Noise(seed + 17) * (isClimax ? 260f : 175f)) * unit * EaseOutQuad(sp);
						Vector2 p = scarCenter + sDir * dist;
						float len = (10f + Noise(seed + 41) * (isClimax ? 34f : 22f)) * unit * (1f - sp * 0.65f);
						Color col = k % 3 == 0 ? Ivory : (k % 3 == 1 ? Gold : Sakura);
						canvas.DrawLine(p, p - sDir * len, new Color(col, flash * 0.95f), (isClimax ? 2.2f : 1.5f) * unit, true);
					}
				}
			}
		}

		// 2. Delayed Detonation Explosion when CommitImpact() lands the damage!
		if (!_impactCommitted)
			return;

		float dt = _age - DamageTime;
		float fade = 1f - Mathf.Clamp(dt / AfterglowDuration, 0f, 1f);
		float fastFade = Mathf.Pow(fade, 2.8f);
		float ringFade = fade * fade;

		foreach (Vector2 target in _targets)
		{
			// Blinding core star + double expanding shockwave ellipses
			DrawStar(canvas, target, (95f + dt * 135f) * unit, Mathf.Pow(fade, 3.6f));
			DrawEllipse(canvas, target, (35f + EaseOutQuad(Mathf.Clamp(dt / 0.55f, 0f, 1f)) * 310f) * unit,
				new Color(Ivory, ringFade * 0.82f), 2.8f * unit);
			DrawEllipse(canvas, target, (20f + EaseOutQuad(Mathf.Clamp(dt / 0.72f, 0f, 1f)) * 390f) * unit,
				new Color(Sakura, ringFade * 0.58f), 1.8f * unit);

			// Shattering radial golden-crimson spark burst
			for (int i = 0; i < 34; i++)
			{
				float angle = i * 2.399963f;
				Vector2 direction = Vector2.FromAngle(angle) * new Vector2(1.1f, 0.68f);
				float distance = (95f + Noise(i + 18) * 320f) * unit * Mathf.Sqrt(dt);
				Vector2 p = target + direction * distance;
				Color c = i % 3 == 0 ? Ivory : (i % 3 == 1 ? Gold : Crimson);
				canvas.DrawLine(p, p - direction * (9f + fastFade * 28f) * unit, new Color(c, ringFade), 2.0f * unit, true);
			}
		}
	}

	private void DrawScreenSlice()
	{
		if (_screenSliceSurface is null || _screenSliceMaterial is null || !_initialized)
			return;
		if (!IsScreenSliceActive(out _, out _, out _, out _, out _, out _, out _))
			return;

		Vector2 viewport = GetViewportRect().Size;
		_screenSliceSurface.DrawSetTransformMatrix(_screenSliceSurface.GetGlobalTransformWithCanvas().AffineInverse());
		_screenSliceSurface.DrawRect(new Rect2(Vector2.Zero, viewport), Colors.White);
		_screenSliceSurface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawLetterbox()
	{
		if (_letterboxSurface is null || !_initialized)
			return;

		float barIn = EaseOutCubic(Mathf.Clamp(_age / 0.22f, 0f, 1f));
		float barOut = _impactCommitted
			? 1f - Smooth(DamageTime + 0.14f, DamageTime + AfterglowDuration - 0.10f, _age)
			: 1f;
		float barRatio = 0.062f * barIn * barOut;
		if (barRatio <= 0.001f)
			return;

		Vector2 viewport = GetViewportRect().Size;
		float h = viewport.Y * barRatio;
		Color barColor = new(0.02f, 0.01f, 0.032f, 0.94f);
		Color rimColor = new(Sakura, 0.28f * barOut);

		_letterboxSurface.DrawSetTransformMatrix(_letterboxSurface.GetGlobalTransformWithCanvas().AffineInverse());
		_letterboxSurface.DrawRect(new Rect2(0f, 0f, viewport.X, h), barColor);
		_letterboxSurface.DrawRect(new Rect2(0f, viewport.Y - h, viewport.X, h), barColor);
		_letterboxSurface.DrawLine(new Vector2(0f, h), new Vector2(viewport.X, h), rimColor, 1.4f, true);
		_letterboxSurface.DrawLine(new Vector2(0f, viewport.Y - h), new Vector2(viewport.X, viewport.Y - h), rimColor, 1.4f, true);
		_letterboxSurface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawVerse()
	{
		Texture2D? verse = VerseIndex == 0 ? VerseA : VerseB;
		if (_captionSurface is null || verse is null || _age < CaptionStart)
			return;

		Vector2 viewport = GetViewportRect().Size;
		float progress = Mathf.Clamp((_age - CaptionStart) / CaptionRevealDuration, 0f, 1f);
		float end = DamageTime + AfterglowDuration;
		float alpha = Smooth(0f, 0.10f, progress) * (1f - Smooth(end - 0.30f, end, _age));
		if (alpha <= 0.001f)
			return;

		Vector2 available = viewport * new Vector2(0.36f, 0.74f);
		Vector2 sourceSize = verse.GetSize();
		float scale = Math.Min(available.X / sourceSize.X, available.Y / sourceSize.Y);
		Vector2 size = sourceSize * scale;
		Vector2 center = viewport * new Vector2(0.28f, 0.51f);
		Rect2 rect = new(center - size * 0.5f, size);

		_captionSurface.DrawSetTransformMatrix(_captionSurface.GetGlobalTransformWithCanvas().AffineInverse());
		if (_captionMaterial is not null)
		{
			_captionSurface.DrawTextureRect(verse, rect, false, new Color(1f, 1f, 1f, alpha));
		}
		else if (progress > 0f)
		{
			_captionSurface.DrawTextureRectRegion(
				verse,
				new Rect2(rect.Position, rect.Size * new Vector2(1f, progress)),
				new Rect2(Vector2.Zero, sourceSize * new Vector2(1f, progress)),
				new Color(1f, 1f, 1f, alpha));
		}
		_captionSurface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private static void DrawStar(Node2D canvas, Vector2 p, float radius, float alpha)
	{
		if (alpha <= 0.001f)
			return;
		for (int i = 0; i < 24; i++)
		{
			canvas.DrawPrimitive(
				[p, p + Vector2.FromAngle(i * Mathf.Tau / 24f) * radius, p + Vector2.FromAngle((i + 1) * Mathf.Tau / 24f) * radius],
				[new Color(Gold, alpha * 0.22f), new Color(Gold, 0f), new Color(Gold, 0f)], []);
		}
		float core = Math.Max(2.5f, radius * 0.07f);
		canvas.DrawColoredPolygon([
			p + new Vector2(-radius, 0f), p + new Vector2(-core, -core),
			p + new Vector2(0f, -radius * 0.45f), p + new Vector2(core, -core),
			p + new Vector2(radius, 0f), p + new Vector2(core, core),
			p + new Vector2(0f, radius * 0.45f), p + new Vector2(-core, core)
		], new Color(Ivory, alpha));
	}

	private static void DrawEllipse(Node2D canvas, Vector2 p, float radius, Color color, float width)
	{
		Vector2[] points = new Vector2[65];
		for (int i = 0; i < points.Length; i++)
			points[i] = p + Vector2.FromAngle(i * Mathf.Tau / 64f) * new Vector2(radius, radius * 0.34f);
		canvas.DrawPolyline(points, color, width, true);
	}

	private static void DrawPetal(Node2D canvas, Vector2 p, float radius, float angle, Color color)
	{
		Vector2[] outline =
		[
			new(0f, 0.9f), new(-0.48f, 0.25f), new(-0.65f, -0.38f),
			new(-0.38f, -0.85f), new(-0.12f, -0.95f), new(0f, -0.70f), new(0.16f, -0.98f),
			new(0.48f, -0.80f), new(0.66f, -0.26f), new(0.43f, 0.36f)
		];
		float tilt = 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(angle));
		Vector2[] shape = new Vector2[outline.Length];
		for (int i = 0; i < outline.Length; i++)
			shape[i] = p + (outline[i] * new Vector2(radius * tilt, radius)).Rotated(angle);
		canvas.DrawColoredPolygon(shape, color);
		canvas.DrawLine(p, p + new Vector2(0f, radius * 0.58f).Rotated(angle),
			new Color(1f, 0.92f, 0.95f, color.A * 0.55f), 1f, true);
	}

	private float Envelope() => Mathf.Clamp(_age / 0.22f, 0f, 1f) *
		(_impactCommitted ? 1f - Mathf.Clamp((_age - DamageTime) / AfterglowDuration, 0f, 1f) : 1f);

	private static float Smooth(float start, float end, float value) =>
		Mathf.SmoothStep(0f, 1f, Mathf.Clamp((value - start) / (end - start), 0f, 1f));

	private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

	private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

	private static float EaseInQuad(float t) => t * t;

	// Local visual noise only: never consume combat RNG or alter multiplayer outcomes.
	private static float Noise(int i)
	{
		float x = Mathf.Sin(i * 127.1f + 311.7f) * 43758.5453f;
		return x - Mathf.Floor(x);
	}
}
