using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.RestSite;

[GlobalClass]
public partial class NMirrorSeaRestSite : Control
{
    private static readonly Vector2 HearthAnchor = new(939f, 678f);
    private static readonly Vector2 HearthTextureUv = new(0.5018f, 0.7029f);

    private static readonly Color FireMixOuter = new(0.88f, 0.25f, 0.74f, 1f);
    private static readonly Color FireMixInner = new(0.22f, 0.05f, 0.30f, 1f);
    private static readonly Color FireAddOuter = new(0.32f, 0.08f, 0.30f, 1f);
    private static readonly Color FireAddInner = new(0.56f, 0.22f, 0.64f, 1f);
    private static readonly Color FireCoreOuter = new(0.96f, 0.58f, 0.94f, 1f);
    private static readonly Color FireCoreInner = new(0f, 0f, 0f, 1f);

    private static readonly Color SparkColor = new(0.96f, 0.56f, 0.95f, 1f);
    private static readonly Color GroundGlowColor = new(0.28f, 0.09f, 0.36f, 0.85f);
    private static readonly Color AmbientLightColor = new(0.76f, 0.34f, 0.92f, 0.24f);
    private static readonly Color FrontGlowColor = new(0.90f, 0.48f, 0.96f, 0.88f);
    private static readonly Color SmokeGlowColor = new(0.84f, 0.32f, 0.78f, 0.05f);
    private static readonly Color FireLightTint = new(0.88f, 0.38f, 0.96f, 0.12f);

    public override void _EnterTree()
    {
        ApplyFirePalette("SteppedFireMix", FireMixOuter, FireMixInner);
        ApplyFirePalette("SteppedFireAdd", FireAddOuter, FireAddInner);
        ApplyFirePalette("SteppedFireAdd1", FireCoreOuter, FireCoreInner);

        Control? lighting = GetNodeOrNull<Control>("%RestSiteLighting");
        if (lighting == null)
            return;

        if (lighting.GetNodeOrNull<CpuParticles2D>("RestSiteGroundLighting2") is { } groundGlow)
            groundGlow.Color = GroundGlowColor;
        if (lighting.GetNodeOrNull<CpuParticles2D>("light_small2") is { } smallGlow)
            smallGlow.Color = AmbientLightColor;
        if (lighting.GetNodeOrNull<CpuParticles2D>("light_front") is { } frontGlow)
            frontGlow.Color = FrontGlowColor;
        if (lighting.GetNodeOrNull<CpuParticles2D>("SteppedFire/smoke/light_small") is { } smokeGlow)
            smokeGlow.Color = SmokeGlowColor;
        if (lighting.GetNodeOrNull<Sprite2D>("FireLight") is { } fireLight)
            fireLight.SelfModulate = FireLightTint;

        if (lighting.GetNodeOrNull<GpuParticles2D>("FireSparks") is { ProcessMaterial: ParticleProcessMaterial sparks } fireSparks)
        {
            ParticleProcessMaterial duplicated = (ParticleProcessMaterial)sparks.Duplicate();
            duplicated.Color = SparkColor;
            fireSparks.ProcessMaterial = duplicated;
        }
    }

    public override void _Ready()
    {
        Viewport? viewport = GetViewport();
        if (viewport != null)
            viewport.SizeChanged += RefreshBackground;
        RefreshBackground();
    }

    public override void _ExitTree()
    {
        Viewport? viewport = GetViewport();
        if (viewport != null)
            viewport.SizeChanged -= RefreshBackground;
    }

    private void ApplyFirePalette(string childName, Color outerColor, Color innerColor)
    {
        Sprite2D? fire = GetNodeOrNull<Sprite2D>("RestSiteLighting/SteppedFire/" + childName);
        if (fire?.Material is not ShaderMaterial source)
            return;

        ShaderMaterial material = (ShaderMaterial)source.Duplicate();
        material.SetShaderParameter("OuterColor", outerColor);
        material.SetShaderParameter("InnerColor", innerColor);
        fire.Material = material;
    }

    private void RefreshBackground()
    {
        TextureRect? background = GetNodeOrNull<TextureRect>("RestSiteBG");
        if (background?.Texture == null)
            return;

        Vector2 textureSize = background.Texture.GetSize();
        if (textureSize.X <= 0f || textureSize.Y <= 0f)
            return;

        Vector2 viewportSize = GetViewportRect().Size;
        Vector2 bgOrigin = GetParent() is Control parent ? parent.Position : new Vector2(26f, 74f);

        float viewLeft = -bgOrigin.X;
        float viewRight = viewLeft + viewportSize.X;
        float viewTop = -bgOrigin.Y;
        float viewBottom = viewTop + viewportSize.Y;

        float requiredWidth = Mathf.Max(
            (HearthAnchor.X - viewLeft) / HearthTextureUv.X,
            (viewRight - HearthAnchor.X) / (1f - HearthTextureUv.X));
        float requiredHeight = Mathf.Max(
            (HearthAnchor.Y - viewTop) / HearthTextureUv.Y,
            (viewBottom - HearthAnchor.Y) / (1f - HearthTextureUv.Y));

        float scale = Mathf.Max(
            Mathf.Max(1920f, requiredWidth) / textureSize.X,
            Mathf.Max(1080f, requiredHeight) / textureSize.Y) * 1.04f;

        background.Size = textureSize * scale;
        background.Position = HearthAnchor - background.Size * HearthTextureUv;
    }
}
