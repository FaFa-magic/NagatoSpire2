using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

/// <summary>
/// Five-frame pixel-registered closed-eye Iaido cut-in for Nagato:
/// coiled koiguchi glint, snappy 160 ms unsheathing draw with GPU directional motion blur,
/// spectral crimson-sakura afterimages, radial anime speed lines, and poised zanshin follow-through.
/// </summary>
public partial class NIaiCinematicLayer : Node2D
{
	public const string Pose0TexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_pose_0.png";
	public const string Pose1TexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_pose_1.png";
	public const string Pose2TexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_pose_2.png";
	public const string Pose3TexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_pose_3.png";
	public const string Pose4TexturePath = "res://NagatoSpire2/images/vfx/iai/nagato_iai_pose_4.png";
	public const string CharacterFxShaderPath = "res://NagatoSpire2/shaders/vfx/iai_character_fx.gdshader";
	public const string SpeedLinesShaderPath = "res://NagatoSpire2/shaders/vfx/iai_speed_lines.gdshader";

	public const int PoseCount = 5;
	public const float GlintPeakTime = 0.23f;
	public const float DrawStart = 0.34f;
	public const float Pose1Time = 0.34f;
	public const float Pose2Time = 0.395f;
	public const float Pose3Time = 0.445f;
	public const float ZanshinTime = 0.495f;
	public const float PortraitBottomOverscan = 0.012f;

	private static readonly Color Sakura = new(1f, 0.56f, 0.74f);
	private static readonly Color Crimson = new(1f, 0.24f, 0.46f);
	private static readonly Color Ivory = new(1f, 0.97f, 0.91f);
	private static readonly Color Gold = new(1f, 0.80f, 0.38f);
	private static readonly Vector2[] QuadUvs = [new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)];

	private readonly Vector2[] _bladeStroke = new Vector2[13];
	private static readonly Vector2[] GuardKeys =
	[
		new(0.419f, 0.636f),
		new(0.348f, 0.572f),
		new(0.325f, 0.434f),
		new(0.252f, 0.431f),
		new(0.230f, 0.781f)
	];

	private static readonly Vector2[] BladeTipKeys =
	[
		new(0.470f, 0.657f),
		new(0.470f, 0.664f),
		new(0.530f, 0.612f),
		new(0.647f, 0.794f),
		new(0.068f, 0.999f)
	];

	private static Vector2 BladePoint(Rect2 portrait, int pose, float t)
	{
		Vector2 uv = pose == 3
			? GuardKeys[pose].BezierInterpolate(new(0.384f, 0.603f), new(0.515f, 0.770f), BladeTipKeys[pose], t)
			: GuardKeys[pose].Lerp(BladeTipKeys[pose], t);
		return portrait.Position + uv * portrait.Size;
	}

	private readonly record struct AfterimageSpec(int PoseIndex, float SpawnTime, float Duration, Vector2 ExtraOffset, Color Tint);

	private static readonly AfterimageSpec[] Afterimages =
	[
		new(0, Pose1Time, 0.17f, new Vector2(0.012f, 0.003f), new Color(1.0f, 0.42f, 0.64f, 1f)),
		new(1, Pose2Time, 0.19f, new Vector2(0.022f, -0.004f), new Color(1.0f, 0.30f, 0.54f, 1f)),
		new(2, Pose3Time, 0.23f, new Vector2(0.034f, -0.008f), new Color(1.0f, 0.20f, 0.44f, 1f))
	];

	private Texture2D?[] _poses = new Texture2D?[PoseCount];
	private Node2D? _speedLinesSurface;
	private ShaderMaterial? _speedLinesMaterial;
	private readonly Node2D?[] _afterimageSurfaces = new Node2D?[3];
	private readonly ShaderMaterial?[] _afterimageMaterials = new ShaderMaterial?[3];
	private Node2D? _portraitSurface;
	private ShaderMaterial? _portraitMaterial;
	private Node2D? _accentSurface;
	private float _age;

	public Shader? CharacterFxShader { get; set; }
	public Shader? SpeedLinesShader { get; set; }

	public void Configure(Texture2D? p0, Texture2D? p1, Texture2D? p2, Texture2D? p3, Texture2D? p4)
	{
		_poses =
		[
			p0,
			p1 ?? p0,
			p2 ?? p1 ?? p0,
			p3 ?? p2 ?? p1 ?? p0,
			p4 ?? p3 ?? p2 ?? p1 ?? p0
		];
	}

	public override void _Ready()
	{
		if (SpeedLinesShader is not null)
		{
			_speedLinesMaterial = new ShaderMaterial { Shader = SpeedLinesShader };
			_speedLinesSurface = new Node2D
			{
				Name = "IaidoRadialSpeedLines",
				Material = _speedLinesMaterial
			};
			_speedLinesSurface.Draw += DrawSpeedLines;
			AddChild(_speedLinesSurface);
		}

		for (int i = 0; i < _afterimageSurfaces.Length; i++)
		{
			int slot = i;
			ShaderMaterial? mat = CharacterFxShader is null ? null : new ShaderMaterial { Shader = CharacterFxShader };
			if (mat is not null)
			{
				mat.SetShaderParameter("silhouette_mix", 0.86f);
				mat.SetShaderParameter("rim_intensity", 0.0f);
				mat.SetShaderParameter("flash_intensity", 0.0f);
			}
			_afterimageMaterials[i] = mat;
			Node2D echo = new() { Name = $"IaidoAfterimage_{i}", Material = mat };
			echo.Draw += () => DrawAfterimage(slot);
			_afterimageSurfaces[i] = echo;
			AddChild(echo);
		}

		_portraitMaterial = CharacterFxShader is null ? null : new ShaderMaterial { Shader = CharacterFxShader };
		_portraitSurface = new Node2D
		{
			Name = "NagatoFivePoseCutIn",
			Material = _portraitMaterial
		};
		_portraitSurface.Draw += DrawMainPortrait;
		AddChild(_portraitSurface);

		_accentSurface = new Node2D
		{
			Name = "KoiguchiGlintAndBladeSparks",
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
		};
		_accentSurface.Draw += DrawUnsheathingAccents;
		AddChild(_accentSurface);
	}

	public void SetTime(float age)
	{
		_age = age;
		UpdateShaderParameters();
		QueueRedraw();
		_speedLinesSurface?.QueueRedraw();
		for (int i = 0; i < _afterimageSurfaces.Length; i++)
			_afterimageSurfaces[i]?.QueueRedraw();
		_portraitSurface?.QueueRedraw();
		_accentSurface?.QueueRedraw();
	}

	private void UpdateShaderParameters()
	{
		if (_speedLinesMaterial is not null)
		{
			float speedIn = Smooth(Pose1Time, Pose3Time, _age);
			float speedOut = 1f - Smooth(NIaiSakuraVfx.Slash2Time, NIaiSakuraVfx.ClimaxCutTime + 0.14f, _age);
			float climaxBoost = Smooth(NIaiSakuraVfx.ClimaxCutTime - 0.03f, NIaiSakuraVfx.ClimaxCutTime + 0.02f, _age) *
				(1f - Smooth(NIaiSakuraVfx.ClimaxCutTime + 0.05f, NIaiSakuraVfx.ClimaxCutTime + 0.24f, _age));
			float intensity = Mathf.Clamp(speedIn * speedOut * 0.72f + climaxBoost * 0.88f, 0f, 1f);
			_speedLinesMaterial.SetShaderParameter("intensity", intensity);
			_speedLinesMaterial.SetShaderParameter("focus_uv", new Vector2(0.66f, 0.54f));
			_speedLinesMaterial.SetShaderParameter("time_offset", _age);
			_speedLinesMaterial.SetShaderParameter("density", 96f);
			_speedLinesMaterial.SetShaderParameter("line_color", new Color(1f, 0.62f, 0.80f, 1f));
			_speedLinesMaterial.SetShaderParameter("core_color", Ivory);
		}

		if (_portraitMaterial is not null)
		{
			Vector2 blurVec = MotionBlurVectorAt(_age);
			float flashProgress = Mathf.Clamp((_age - Pose1Time) / 0.22f, 0f, 1f);
			float flashIntensity = Mathf.Sin(flashProgress * Mathf.Pi) * (_age >= Pose1Time && _age <= ZanshinTime + 0.10f ? 0.92f : 0f);
			float rim = 0.42f + 0.48f * Smooth(Pose1Time, Pose3Time, _age) * (1f - Smooth(ZanshinTime + 0.25f, NIaiSakuraVfx.CaptionStart + 0.20f, _age));

			_portraitMaterial.SetShaderParameter("motion_blur_vec", blurVec);
			_portraitMaterial.SetShaderParameter("flash_sweep", Mathf.Lerp(-0.35f, 1.35f, flashProgress));
			_portraitMaterial.SetShaderParameter("flash_intensity", flashIntensity);
			_portraitMaterial.SetShaderParameter("rim_intensity", rim);
			_portraitMaterial.SetShaderParameter("silhouette_mix", 0.0f);
			_portraitMaterial.SetShaderParameter("rim_color", new Color(1f, 0.56f, 0.76f, 1f));
		}
	}

	public static int ActivePoseIndexAt(float age) => age switch
	{
		< Pose1Time => 0,
		< Pose2Time => 1,
		< Pose3Time => 2,
		< ZanshinTime => 3,
		_ => 4
	};

	private static Vector2 MotionBlurVectorAt(float age)
	{
		if (age < Pose1Time || age > ZanshinTime + 0.085f)
			return Vector2.Zero;
		if (age < Pose2Time)
		{
			float k = 1f - (age - Pose1Time) / (Pose2Time - Pose1Time);
			return new Vector2(-0.011f, -0.006f) * (0.45f + 0.55f * k);
		}
		if (age < Pose3Time)
			return new Vector2(-0.022f, -0.011f);
		if (age < ZanshinTime)
			return new Vector2(-0.032f, 0.015f);

		float settle = 1f - Mathf.Clamp((age - ZanshinTime) / 0.085f, 0f, 1f);
		return new Vector2(-0.018f, 0.011f) * (settle * settle);
	}

	private static float PortraitOpacityAt(float age) =>
		0.96f * Smooth(0.01f, 0.16f, age) *
		(1f - Smooth(NIaiSakuraVfx.CaptionStart + 0.08f, NIaiSakuraVfx.DamageTime - 0.04f, age));

	private static Rect2 PortraitRectAt(Vector2 viewport, Vector2 textureSize, float age)
	{
		float enter = EaseOutCubic(Mathf.Clamp(age / 0.22f, 0f, 1f));
		float drawThrust = EaseOutCubic(Mathf.Clamp((age - DrawStart) / (ZanshinTime - DrawStart), 0f, 1f));
		float recoilSettle = EaseOutCubic(Mathf.Clamp((age - ZanshinTime) / 0.18f, 0f, 1f));

		float scaleBoost = 1f + drawThrust * 0.052f - recoilSettle * 0.020f;
		Rect2 region = new(viewport * new Vector2(0.36f, 0.04f), viewport * new Vector2(0.64f, 0.96f));
		float baseScale = Math.Min(region.Size.X / textureSize.X, region.Size.Y / textureSize.Y) * scaleBoost;
		Vector2 size = textureSize * baseScale;

		float slideInX = (1f - enter) * viewport.X * 0.042f;
		float lungeX = (-drawThrust * 0.042f + recoilSettle * 0.016f) * viewport.X;
		float breatheY = Mathf.Sin(age * 3.1f) * viewport.Y * 0.0022f;
		float lungeY = (Mathf.Sin(drawThrust * Mathf.Pi) * 0.008f) * viewport.Y;

		float bottom = viewport.Y + size.Y * PortraitBottomOverscan + breatheY + lungeY;
		float rightEdge = viewport.X * 1.015f + slideInX + lungeX;
		return new Rect2(new Vector2(rightEdge - size.X, bottom - size.Y), size);
	}

	public override void _Draw()
	{
		float alpha = PortraitOpacityAt(_age);
		if (alpha <= 0.001f)
			return;

		Vector2 viewport = GetViewportRect().Size;
		DrawSetTransformMatrix(GetGlobalTransformWithCanvas().AffineInverse());

		// Sumi-ink diagonal cut-in framing band behind Nagato so she pops dramatically off any combat background.
		float ink = alpha * 0.46f;
		DrawColoredPolygon([
			viewport * new Vector2(0.45f, 0.0f),
			viewport * new Vector2(1.0f, 0.0f),
			viewport * new Vector2(1.0f, 1.0f),
			viewport * new Vector2(0.56f, 1.0f),
			viewport * new Vector2(0.49f, 0.62f)
		], new Color(0.038f, 0.018f, 0.058f, ink));

		// Subtle crimson-gold diagonal accent slash frame lining the left border of Nagato's cut-in.
		float lineAlpha = alpha * (0.28f + 0.42f * Smooth(DrawStart, ZanshinTime, _age));
		DrawLine(viewport * new Vector2(0.45f, 0.0f), viewport * new Vector2(0.56f, 1.0f),
			new Color(Sakura, lineAlpha * 0.25f), 10f * (viewport.Y / 1080f), true);
		DrawLine(viewport * new Vector2(0.45f, 0.0f), viewport * new Vector2(0.56f, 1.0f),
			new Color(Ivory, lineAlpha * 0.65f), 1.8f * (viewport.Y / 1080f), true);

		DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawSpeedLines()
	{
		if (_speedLinesSurface is null || _speedLinesMaterial is null)
			return;
		if (_age < Pose1Time - 0.02f || _age > NIaiSakuraVfx.ClimaxCutTime + 0.28f)
			return;
		Vector2 viewport = GetViewportRect().Size;
		_speedLinesSurface.DrawSetTransformMatrix(_speedLinesSurface.GetGlobalTransformWithCanvas().AffineInverse());
		Vector2[] pts = [Vector2.Zero, new(viewport.X, 0f), viewport, new(0f, viewport.Y)];
		Color[] cols = [Colors.White, Colors.White, Colors.White, Colors.White];
		_speedLinesSurface.DrawPolygon(pts, cols, QuadUvs);
		_speedLinesSurface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawAfterimage(int slot)
	{
		Node2D? surface = _afterimageSurfaces[slot];
		if (surface is null)
			return;
		AfterimageSpec spec = Afterimages[slot];
		float t = (_age - spec.SpawnTime) / spec.Duration;
		if (t <= 0f || t >= 1f)
			return;
		Texture2D? pose = _poses[spec.PoseIndex];
		if (pose is null)
			return;

		float portraitAlpha = PortraitOpacityAt(_age);
		if (portraitAlpha <= 0.001f)
			return;

		Vector2 viewport = GetViewportRect().Size;
		Rect2 rect = PortraitRectAt(viewport, pose.GetSize(), spec.SpawnTime);
		// Trail drifts slightly backward-right while dissipating like an anime speed echo.
		rect.Position += spec.ExtraOffset * viewport * (0.4f + t * 0.9f);
		float alpha = (1f - t) * (1f - t) * 0.52f * portraitAlpha;

		if (_afterimageMaterials[slot] is { } mat)
		{
			mat.SetShaderParameter("silhouette_color", spec.Tint);
			mat.SetShaderParameter("motion_blur_vec", new Vector2(-0.016f, -0.005f) * (1f - t));
		}

		surface.DrawSetTransformMatrix(surface.GetGlobalTransformWithCanvas().AffineInverse());
		surface.DrawTextureRect(pose, rect, false, new Color(1f, 1f, 1f, alpha));
		surface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawMainPortrait()
	{
		float alpha = PortraitOpacityAt(_age);
		if (_portraitSurface is null || alpha <= 0.001f)
			return;

		int poseIdx = ActivePoseIndexAt(_age);
		Texture2D? pose = _poses[poseIdx];
		if (pose is null)
			return;

		Vector2 viewport = GetViewportRect().Size;
		Rect2 rect = PortraitRectAt(viewport, pose.GetSize(), _age);

		_portraitSurface.DrawSetTransformMatrix(_portraitSurface.GetGlobalTransformWithCanvas().AffineInverse());
		_portraitSurface.DrawTextureRect(pose, rect, false, new Color(1f, 1f, 1f, alpha));
		_portraitSurface.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private void DrawUnsheathingAccents()
	{
		if (_accentSurface is null || _poses[0] is null)
			return;
		float portraitAlpha = PortraitOpacityAt(_age);
		if (portraitAlpha <= 0.001f)
			return;

		Node2D canvas = _accentSurface;
		Vector2 viewport = GetViewportRect().Size;
		Rect2 portrait = PortraitRectAt(viewport, _poses[0]!.GetSize(), _age);
		float unit = viewport.Y / 1080f;

		canvas.DrawSetTransformMatrix(canvas.GetGlobalTransformWithCanvas().AffineInverse());

		// 1. Koiguchi ("click") golden anamorphic glint dead-on Nagato's golden tsuba!
		if (_age >= 0.14f && _age <= 0.38f)
		{
			float gt = Mathf.Clamp((_age - 0.14f) / 0.24f, 0f, 1f);
			float flare = Mathf.Pow(Mathf.Sin(gt * Mathf.Pi), 1.4f);
			Vector2 tsuba = portrait.Position + GuardKeys[0] * portrait.Size;
			DrawAnamorphicStar(canvas, tsuba, (46f + flare * 88f) * unit, (140f + flare * 210f) * unit, flare);
		}

		// 2. Incandescent unsheathing blade streaks + flying steel sparks & sakura fragments during Pose 1..4!
		if (_age >= Pose1Time && _age <= ZanshinTime + 0.34f)
		{
			float env = Smooth(Pose1Time, Pose1Time + 0.04f, _age) *
				(1f - Smooth(ZanshinTime + 0.06f, ZanshinTime + 0.34f, _age));

			for (int echo = 0; echo < 5; echo++)
			{
				float sampleAge = _age - echo * 0.014f;
				if (sampleAge < Pose1Time || sampleAge > ZanshinTime + 0.14f)
					continue;
				int idx = ActivePoseIndexAt(sampleAge);
				for (int j = 0; j < _bladeStroke.Length; j++)
					_bladeStroke[j] = BladePoint(portrait, idx, (float)j / (_bladeStroke.Length - 1));
				float fade = env * (1f - echo / 5f);
				canvas.DrawPolyline(_bladeStroke, new Color(Crimson, fade * 0.22f), 14f * unit, true);
				canvas.DrawPolyline(_bladeStroke, new Color(Sakura, fade * 0.45f), 5.5f * unit, true);
				canvas.DrawPolyline(_bladeStroke, new Color(Ivory, fade * 0.92f), 1.8f * unit, true);
			}

			for (int i = 0; i < 42; i++)
			{
				float birth = Pose1Time + Noise(i + 10) * 0.18f;
				float life = 0.22f + Noise(i + 40) * 0.18f;
				float t = (_age - birth) / life;
				if (t <= 0f || t >= 1f)
					continue;

				int idx = ActivePoseIndexAt(birth);
				Vector2 p = BladePoint(portrait, idx, Noise(i + 70));
				Vector2 vel = new Vector2(-190f - Noise(i + 95) * 260f, -65f + (Noise(i + 120) - 0.4f) * 180f) * unit;
				Vector2 pos = p + vel * t + new Vector2(0f, 110f * t * t * unit);
				float fade = Mathf.Sin(t * Mathf.Pi) * (1f - t) * 0.88f;

				if (i % 3 == 0)
				{
					DrawPetal(canvas, pos, (5f + Noise(i + 150) * 6f) * unit, i * 1.9f + t * 7f, new Color(Sakura, fade));
				}
				else
				{
					Vector2 tail = pos - vel.Normalized() * (12f + Noise(i + 175) * 24f) * unit * (1f - t * 0.5f);
					canvas.DrawLine(pos, tail, new Color(i % 2 == 0 ? Ivory : Gold, fade), 1.8f * unit, true);
				}
			}
		}

		canvas.DrawSetTransformMatrix(Transform2D.Identity);
	}

	private static void DrawAnamorphicStar(Node2D canvas, Vector2 p, float starR, float flareW, float alpha)
	{
		if (alpha <= 0.001f)
			return;
		// Soft radial glow halo
		for (int i = 0; i < 24; i++)
		{
			float a0 = i * Mathf.Tau / 24f;
			float a1 = (i + 1) * Mathf.Tau / 24f;
			canvas.DrawPrimitive(
				[p, p + Vector2.FromAngle(a0) * starR, p + Vector2.FromAngle(a1) * starR],
				[new Color(Gold, alpha * 0.34f), new Color(Gold, 0f), new Color(Gold, 0f)], []);
		}

		// Razor horizontal anamorphic lens streak
		canvas.DrawLine(p - new Vector2(flareW, 0f), p + new Vector2(flareW, 0f), new Color(Sakura, alpha * 0.38f), 7f, true);
		canvas.DrawLine(p - new Vector2(flareW * 0.85f, 0f), p + new Vector2(flareW * 0.85f, 0f), new Color(Ivory, alpha * 0.95f), 2.1f, true);

		// Crisp 4-point star diamond
		float core = starR * 0.08f;
		canvas.DrawColoredPolygon([
			p + new Vector2(-starR, 0f), p + new Vector2(-core, -core),
			p + new Vector2(0f, -starR * 0.65f), p + new Vector2(core, -core),
			p + new Vector2(starR, 0f), p + new Vector2(core, core),
			p + new Vector2(0f, starR * 0.65f), p + new Vector2(-core, core)
		], new Color(Ivory, alpha));
	}

	private static void DrawPetal(Node2D canvas, Vector2 point, float radius, float angle, Color color)
	{
		Vector2[] petal =
		[
			new(0f, 0.9f), new(-0.55f, 0.15f), new(-0.62f, -0.42f),
			new(-0.26f, -0.95f), new(0f, -0.70f), new(0.24f, -0.95f),
			new(0.64f, -0.32f), new(0.38f, 0.4f)
		];
		for (int j = 0; j < petal.Length; j++)
			petal[j] = point + (petal[j] * new Vector2(radius * 0.65f, radius)).Rotated(angle);
		canvas.DrawColoredPolygon(petal, color);
	}

	private static float Smooth(float start, float end, float value) =>
		Mathf.SmoothStep(0f, 1f, Mathf.Clamp((value - start) / (end - start), 0f, 1f));

	private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

	private static float Noise(int value)
	{
		float n = Mathf.Sin(value * 127.1f + 311.7f) * 43758.5453f;
		return n - Mathf.Floor(n);
	}
}
