using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoCardPileFrame : Control
{
	private const string NodeName = "NagatoCardPileFrame";
	internal const string CornerTexturePath = "res://NagatoSpire2/images/ui/loading/loading_pile_corner_sakura.png";

	private static Texture2D? _cornerTexture;

	private readonly struct EdgePetal
	{
		public readonly int Edge; // 0 = left, 1 = right, 2 = top, 3 = bottom
		public readonly float Along;
		public readonly float Depth;
		public readonly float Speed;
		public readonly float Drift;
		public readonly float Phase;
		public readonly float Spin;
		public readonly float Scale;
		public readonly float Alpha;
		public readonly Color Color;

		public EdgePetal(int edge, float along, float depth, float speed, float drift,
			float phase, float spin, float scale, float alpha, Color color)
		{
			Edge = edge;
			Along = along;
			Depth = depth;
			Speed = speed;
			Drift = drift;
			Phase = phase;
			Spin = spin;
			Scale = scale;
			Alpha = alpha;
			Color = color;
		}
	}

	private static readonly EdgePetal[] Petals = BuildPetals();

	private float _time;
	private float _reveal;

	public static void Attach(NCardPileScreen screen)
	{
		if (!GodotObject.IsInstanceValid(screen) || screen.HasNode(NodeName))
			return;

		var pile = screen.Pile;
		bool loading = pile.Type == NagatoLoadingPile.PileType;
		if (!loading)
		{
			if (pile.Type is not (PileType.Draw or PileType.Discard or PileType.Exhaust))
				return;
			var player = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault(LocalContext.IsMe);
			if (player?.Character is not NagatoCharacter || CardPile.Get(pile.Type, player) != pile)
				return;
		}

		var frame = new NNagatoCardPileFrame
		{
			Name = NodeName,
			MouseFilter = MouseFilterEnum.Ignore
		};
		frame.SetAnchorsPreset(LayoutPreset.FullRect);
		screen.AddChild(frame);

		// Place right above Background (index 0) and behind CardGrid, BackButton, and BottomText.
		if (screen.GetChildCount() > 1)
			screen.MoveChild(frame, 1);

		if (loading)
			ApplyBottomInfoBanner(screen);
	}

	private static void ApplyBottomInfoBanner(NCardPileScreen screen)
	{
		if (screen.GetNodeOrNull<MegaRichTextLabel>("%BottomLabel") is not { } bottomLabel ||
			!GodotObject.IsInstanceValid(bottomLabel))
			return;

		string info = new LocString("static_hover_tips", "NAGATO_SPIRE2_CARDPILE_LOADING_PILE.description")
			.GetFormattedText();
		if (string.IsNullOrWhiteSpace(info))
			return;

		bottomLabel.Text = "[center]" + info;
		bottomLabel.Visible = true;

		if (screen.GetNodeOrNull<ColorRect>("BottomText/ColorRect") is { } bannerBg &&
			GodotObject.IsInstanceValid(bannerBg))
			bannerBg.Color = new Color(0.11f, 0.042f, 0.068f, 0.84f);
	}

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		EnsureTextureLoaded();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_time += dt;
		if (_reveal < 1f)
			_reveal = Mathf.Min(1f, _reveal + dt / 0.42f);
		QueueRedraw();
	}

	public override void _Draw()
	{
		Vector2 size = Size;
		if (size.X < 64f || size.Y < 64f)
			return;

		float ease = 1f - Mathf.Pow(1f - _reveal, 3f);
		if (ease <= 0.001f)
			return;

		float uiScale = Mathf.Clamp(size.Y / 1080f, 0.55f, 1.5f);
		float topMargin = 86f * uiScale;
		float sideMargin = 18f * uiScale;
		float bottomMargin = 18f * uiScale;

		float left = sideMargin;
		float right = size.X - sideMargin;
		float top = topMargin;
		float bottom = size.Y - bottomMargin;
		if (right - left < 120f || bottom - top < 120f)
			return;

		float cornerSize = Mathf.Clamp(Mathf.Min(right - left, bottom - top) * 0.305f, 185f, 320f);
		float s = cornerSize / 512f;

		DrawPerimeterGlow(size, top, ease, uiScale);
		DrawConnectingRails(left, top, right, bottom, cornerSize, s, ease);
		DrawTopCenterCrest((left + right) * 0.5f, top + 29.5f * s, s, ease);
		DrawCornerOrnaments(left, top, right, bottom, cornerSize, ease);
		DrawPerimeterPetals(left, top, right, bottom, uiScale, ease);
	}

	private static void EnsureTextureLoaded()
	{
		if (_cornerTexture != null && GodotObject.IsInstanceValid(_cornerTexture))
			return;
		if (ResourceLoader.Exists(CornerTexturePath))
			_cornerTexture = ResourceLoader.Load<Texture2D>(CornerTexturePath);
	}

	private void DrawPerimeterGlow(Vector2 size, float topEdge, float alpha, float uiScale)
	{
		float band = 68f * uiScale;
		Color outer = new(0.24f, 0.06f, 0.12f, 0.34f * alpha);
		Color clear = new(0.24f, 0.06f, 0.12f, 0f);

		// Top edge vignette (starting cleanly below STS2 TopBar)
		DrawGradientQuad(
			new Vector2(0f, topEdge - 6f * uiScale),
			new Vector2(size.X, topEdge - 6f * uiScale),
			new Vector2(size.X, topEdge + band),
			new Vector2(0f, topEdge + band),
			outer, outer, clear, clear);

		// Bottom edge vignette
		DrawGradientQuad(
			new Vector2(0f, size.Y - band),
			new Vector2(size.X, size.Y - band),
			new Vector2(size.X, size.Y),
			new Vector2(0f, size.Y),
			clear, clear, outer, outer);

		// Left edge vignette
		DrawGradientQuad(
			new Vector2(0f, topEdge - 6f * uiScale),
			new Vector2(band, topEdge - 6f * uiScale),
			new Vector2(band, size.Y),
			new Vector2(0f, size.Y),
			outer, clear, clear, outer);

		// Right edge vignette
		DrawGradientQuad(
			new Vector2(size.X - band, topEdge - 6f * uiScale),
			new Vector2(size.X, topEdge - 6f * uiScale),
			new Vector2(size.X, size.Y),
			new Vector2(size.X - band, size.Y),
			clear, outer, outer, clear);
	}

	private void DrawGradientQuad(
		Vector2 a, Vector2 b, Vector2 c, Vector2 d,
		Color ca, Color cb, Color cc, Color cd)
	{
		DrawPolygon([a, b, c, d], [ca, cb, cc, cd]);
	}

	private void DrawConnectingRails(
		float left, float top, float right, float bottom,
		float cornerSize, float s, float alpha)
	{
		// Subtle breathing shimmer across the antique-brass rails.
		float shimmer = 0.5f + 0.5f * Mathf.Sin(_time * 1.4f);

		Color shadowCol = new(0.08f, 0.03f, 0.05f, 0.56f * alpha);
		Color lacquerCol = new(0.24f, 0.18f, 0.18f, 0.88f * alpha);
		Color brassOuter = new(0.74f, 0.61f, 0.44f, 0.94f * alpha);
		Color brassInner = new(0.69f, 0.55f, 0.41f, 0.88f * alpha);
		Color brassHighlight = new(0.95f, 0.86f, 0.68f, (0.42f + 0.16f * shimmer) * alpha);
		Color sakuraTint = new(0.95f, 0.56f, 0.68f, (0.12f + 0.05f * shimmer) * alpha);

		// Exact rail offsets measured from loading_pile_corner_sakura.png (512x512).
		float hOuterY = 21.0f * s;
		float hLacquerTop = 24.5f * s;
		float hLacquerBot = 38.5f * s;
		float hInnerY = 41.5f * s;
		float hOuterW = Mathf.Max(2.2f, 5.5f * s);
		float hInnerW = Mathf.Max(1.6f, 4.0f * s);

		float vOuterX = 22.0f * s;
		float vLacquerLeft = 25.5f * s;
		float vLacquerRight = 39.5f * s;
		float vInnerX = 42.5f * s;
		float vOuterW = Mathf.Max(2.2f, 5.2f * s);
		float vInnerW = Mathf.Max(1.6f, 3.8f * s);

		float hStart = left + cornerSize * 0.84f;
		float hEnd = right - cornerSize * 0.84f;
		if (hEnd > hStart)
		{
			// Top rail
			DrawHorizontalRail(hStart, hEnd, top, 1f,
				hOuterY, hLacquerTop, hLacquerBot, hInnerY, hOuterW, hInnerW,
				shadowCol, lacquerCol, brassOuter, brassInner, brassHighlight, sakuraTint);

			// Bottom rail (mirrored vertically)
			DrawHorizontalRail(hStart, hEnd, bottom, -1f,
				hOuterY, hLacquerTop, hLacquerBot, hInnerY, hOuterW, hInnerW,
				shadowCol, lacquerCol, brassOuter, brassInner, brassHighlight, sakuraTint);
		}

		float vStart = top + cornerSize * 0.84f;
		float vEnd = bottom - cornerSize * 0.84f;
		if (vEnd > vStart)
		{
			// Left rail
			DrawVerticalRail(vStart, vEnd, left, 1f,
				vOuterX, vLacquerLeft, vLacquerRight, vInnerX, vOuterW, vInnerW,
				shadowCol, lacquerCol, brassOuter, brassInner, brassHighlight, sakuraTint);

			// Right rail (mirrored horizontally)
			DrawVerticalRail(vStart, vEnd, right, -1f,
				vOuterX, vLacquerLeft, vLacquerRight, vInnerX, vOuterW, vInnerW,
				shadowCol, lacquerCol, brassOuter, brassInner, brassHighlight, sakuraTint);
		}
	}

	private void DrawHorizontalRail(
		float x0, float x1, float edgeY, float dir,
		float outerOff, float lacqA, float lacqB, float innerOff, float outerW, float innerW,
		Color shadowCol, Color lacquerCol, Color brassOuter, Color brassInner, Color highlight, Color sakuraTint)
	{
		float w = x1 - x0;
		float yShadow = edgeY + dir * (innerOff + innerW * 0.9f);
		DrawLine(new Vector2(x0, yShadow), new Vector2(x1, yShadow), shadowCol, Mathf.Max(1.5f, innerW * 0.6f), true);

		// Soft sakura ambient glow under the rail
		float yGlowMin = Mathf.Min(edgeY + dir * (outerOff - outerW), edgeY + dir * (innerOff + innerW * 1.4f));
		float yGlowMax = Mathf.Max(edgeY + dir * (outerOff - outerW), edgeY + dir * (innerOff + innerW * 1.4f));
		DrawRect(new Rect2(x0, yGlowMin, w, yGlowMax - yGlowMin), sakuraTint);

		// Dark lacquer channel between the two brass rails
		float yLacMin = Mathf.Min(edgeY + dir * lacqA, edgeY + dir * lacqB);
		float yLacMax = Mathf.Max(edgeY + dir * lacqA, edgeY + dir * lacqB);
		DrawRect(new Rect2(x0, yLacMin, w, yLacMax - yLacMin), lacquerCol);

		// Outer & inner brass rails + specular highlight line
		float yOuter = edgeY + dir * outerOff;
		float yInner = edgeY + dir * innerOff;
		DrawLine(new Vector2(x0, yOuter), new Vector2(x1, yOuter), brassOuter, outerW, true);
		DrawLine(new Vector2(x0, yOuter - dir * (outerW * 0.28f)), new Vector2(x1, yOuter - dir * (outerW * 0.28f)),
			highlight, Mathf.Max(1f, outerW * 0.28f), true);
		DrawLine(new Vector2(x0, yInner), new Vector2(x1, yInner), brassInner, innerW, true);
	}

	private void DrawVerticalRail(
		float y0, float y1, float edgeX, float dir,
		float outerOff, float lacqA, float lacqB, float innerOff, float outerW, float innerW,
		Color shadowCol, Color lacquerCol, Color brassOuter, Color brassInner, Color highlight, Color sakuraTint)
	{
		float h = y1 - y0;
		float xShadow = edgeX + dir * (innerOff + innerW * 0.9f);
		DrawLine(new Vector2(xShadow, y0), new Vector2(xShadow, y1), shadowCol, Mathf.Max(1.5f, innerW * 0.6f), true);

		float xGlowMin = Mathf.Min(edgeX + dir * (outerOff - outerW), edgeX + dir * (innerOff + innerW * 1.4f));
		float xGlowMax = Mathf.Max(edgeX + dir * (outerOff - outerW), edgeX + dir * (innerOff + innerW * 1.4f));
		DrawRect(new Rect2(xGlowMin, y0, xGlowMax - xGlowMin, h), sakuraTint);

		float xLacMin = Mathf.Min(edgeX + dir * lacqA, edgeX + dir * lacqB);
		float xLacMax = Mathf.Max(edgeX + dir * lacqA, edgeX + dir * lacqB);
		DrawRect(new Rect2(xLacMin, y0, xLacMax - xLacMin, h), lacquerCol);

		float xOuter = edgeX + dir * outerOff;
		float xInner = edgeX + dir * innerOff;
		DrawLine(new Vector2(xOuter, y0), new Vector2(xOuter, y1), brassOuter, outerW, true);
		DrawLine(new Vector2(xOuter - dir * (outerW * 0.28f), y0), new Vector2(xOuter - dir * (outerW * 0.28f), y1),
			highlight, Mathf.Max(1f, outerW * 0.28f), true);
		DrawLine(new Vector2(xInner, y0), new Vector2(xInner, y1), brassInner, innerW, true);
	}

	private void DrawTopCenterCrest(float cx, float cy, float s, float alpha)
	{
		float r = Mathf.Max(11f, 22f * s);
		float glow = 0.5f + 0.5f * Mathf.Sin(_time * 1.8f);

		// Lacquer diamond medallion backing on the top center rail
		Vector2[] outerDiamond =
		[
			new(cx, cy - r * 0.95f),
			new(cx + r * 2.15f, cy),
			new(cx, cy + r * 0.95f),
			new(cx - r * 2.15f, cy)
		];
		DrawColoredPolygon(outerDiamond, new Color(0.18f, 0.11f, 0.13f, 0.94f * alpha));
		DrawPolyline([.. outerDiamond, outerDiamond[0]], new Color(0.84f, 0.70f, 0.50f, 0.94f * alpha),
			Mathf.Max(1.6f, 3.0f * s), true);

		// Delicate 5-petal sakura bloom in the center of the medallion
		float petalR = r * 0.56f;
		Color petalCol = new(0.99f, 0.75f, 0.83f, (0.86f + 0.10f * glow) * alpha);
		for (int i = 0; i < 5; i++)
		{
			float ang = -Mathf.Pi * 0.5f + i * (Mathf.Tau / 5f);
			DrawSakuraPetal(new Vector2(cx, cy) + Vector2.FromAngle(ang) * (petalR * 0.62f),
				ang, petalR * 0.64f, petalCol);
		}
		DrawCircle(new Vector2(cx, cy), r * 0.17f, new Color(0.98f, 0.88f, 0.60f, 0.95f * alpha));

		// Side brass accent studs
		float studX = r * 2.75f;
		Color studCol = new(0.90f, 0.78f, 0.57f, 0.88f * alpha);
		DrawCircle(new Vector2(cx - studX, cy), Mathf.Max(2.2f, 4.0f * s), studCol);
		DrawCircle(new Vector2(cx + studX, cy), Mathf.Max(2.2f, 4.0f * s), studCol);
	}

	private void DrawCornerOrnaments(float left, float top, float right, float bottom, float cornerSize, float alpha)
	{
		EnsureTextureLoaded();
		if (_cornerTexture == null || !GodotObject.IsInstanceValid(_cornerTexture))
			return;

		float pulse = 1f + 0.025f * Mathf.Sin(_time * 1.15f);
		Color tint = new(pulse, 0.98f * pulse, 0.99f * pulse, alpha);
		Rect2 rect = new(Vector2.Zero, new Vector2(cornerSize, cornerSize));

		// Top-Left (original)
		DrawSetTransform(new Vector2(left, top), 0f, Vector2.One);
		DrawTextureRect(_cornerTexture, rect, false, tint);

		// Top-Right (horizontally mirrored)
		DrawSetTransform(new Vector2(right, top), 0f, new Vector2(-1f, 1f));
		DrawTextureRect(_cornerTexture, rect, false, tint);

		// Bottom-Left (vertically mirrored)
		DrawSetTransform(new Vector2(left, bottom), 0f, new Vector2(1f, -1f));
		DrawTextureRect(_cornerTexture, rect, false, tint);

		// Bottom-Right (mirrored both axes)
		DrawSetTransform(new Vector2(right, bottom), 0f, new Vector2(-1f, -1f));
		DrawTextureRect(_cornerTexture, rect, false, tint);

		DrawSetTransform(Vector2.Zero);
	}

	private void DrawPerimeterPetals(float left, float top, float right, float bottom, float uiScale, float alpha)
	{
		float w = right - left;
		float h = bottom - top;
		float band = 56f * uiScale;

		for (int i = 0; i < Petals.Length; i++)
		{
			EdgePetal p = Petals[i];
			float cycle = (_time * p.Speed + p.Phase) % 1f;
			float fade = Mathf.Sin(cycle * Mathf.Pi);
			float petalAlpha = p.Alpha * fade * alpha;
			if (petalAlpha <= 0.01f)
				continue;

			float sway = Mathf.Sin(_time * (1.2f + p.Drift) + p.Phase * Mathf.Tau) * 14f * uiScale;
			float depthOff = p.Depth * band;
			Vector2 pos = p.Edge switch
			{
				0 => new Vector2(left + depthOff + sway * 0.45f, top + cycle * h),
				1 => new Vector2(right - depthOff + sway * 0.45f, top + cycle * h),
				2 => new Vector2(
					Mathf.Clamp(left + (0.08f + 0.84f * p.Along) * w + (cycle - 0.5f) * 110f * uiScale, left + 20f, right - 20f),
					top + depthOff * 0.55f + cycle * 24f * uiScale + sway * 0.2f),
				_ => new Vector2(
					Mathf.Clamp(left + (0.08f + 0.84f * p.Along) * w + (cycle - 0.5f) * 110f * uiScale, left + 20f, right - 20f),
					bottom - depthOff * 0.85f + cycle * 20f * uiScale + sway * 0.2f)
			};

			float rot = _time * p.Spin + p.Phase * Mathf.Tau;
			float petalSize = p.Scale * 8.5f * uiScale;
			Color col = new(p.Color.R, p.Color.G, p.Color.B, petalAlpha);
			DrawSakuraPetal(pos, rot, petalSize, col);
		}
	}

	private void DrawSakuraPetal(Vector2 center, float angle, float radius, Color color)
	{
		float cos = Mathf.Cos(angle);
		float sin = Mathf.Sin(angle);
		Vector2 Local(float x, float y) => new(
			center.X + (x * cos - y * sin) * radius,
			center.Y + (x * sin + y * cos) * radius);

		// Notched sakura petal silhouette (pointed base, flared sides, subtle V-notch at tip)
		Vector2[] pts =
		[
			Local(-0.85f, 0.00f),
			Local(-0.20f, -0.58f),
			Local(0.58f, -0.52f),
			Local(0.98f, -0.22f),
			Local(0.72f, 0.00f),
			Local(0.98f, 0.22f),
			Local(0.58f, 0.52f),
			Local(-0.20f, 0.58f)
		];
		DrawColoredPolygon(pts, color);
	}

	private static EdgePetal[] BuildPetals()
	{
		Color[] palette =
		[
			new("FFC7D9"),
			new("F8A6C2"),
			new("FFE1EC"),
			new("F495B4")
		];

		// Deterministic visual-only scatter along outer edges (never consumes combat RNG).
		var list = new EdgePetal[18];
		for (int i = 0; i < list.Length; i++)
		{
			float h1 = Hash01(i * 17 + 3);
			float h2 = Hash01(i * 29 + 11);
			float h3 = Hash01(i * 43 + 7);
			float h4 = Hash01(i * 59 + 19);
			float h5 = Hash01(i * 71 + 23);

			// More petals along left/right edges (5 each), 4 along top, 4 along bottom.
			int edge = i switch
			{
				< 5 => 0,
				< 10 => 1,
				< 14 => 2,
				_ => 3
			};

			list[i] = new EdgePetal(
				edge: edge,
				along: h1,
				depth: 0.25f + 0.72f * h2,
				speed: 0.032f + 0.028f * h3,
				drift: 0.4f + 0.9f * h4,
				phase: h5,
				spin: (h2 > 0.5f ? 1f : -1f) * (0.45f + 0.75f * h1),
				scale: 0.72f + 0.55f * h4,
				alpha: 0.26f + 0.24f * h3,
				color: palette[i % palette.Length]);
		}
		return list;
	}

	private static float Hash01(int n)
	{
		uint x = (uint)n;
		x ^= x << 13;
		x ^= x >> 17;
		x ^= x << 5;
		return (x & 0x00FFFFFF) / 16777216f;
	}
}
