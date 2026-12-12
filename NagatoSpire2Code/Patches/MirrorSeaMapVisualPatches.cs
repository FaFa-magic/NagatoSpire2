using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Events;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

internal static class MirrorSeaMapVisuals
{
    internal static readonly AccessTools.FieldRef<NMapScreen, RunState> ScreenRunState =
        AccessTools.FieldRefAccess<NMapScreen, RunState>("_runState");
    internal static readonly AccessTools.FieldRef<NMapScreen, Control> MapContainer =
        AccessTools.FieldRefAccess<NMapScreen, Control>("_mapContainer");
    internal static readonly AccessTools.FieldRef<NMapScreen, NMapBg> MapBgContainer =
        AccessTools.FieldRefAccess<NMapScreen, NMapBg>("_mapBgContainer");
    internal static readonly AccessTools.FieldRef<NMapScreen, Control> PathsContainer =
        AccessTools.FieldRefAccess<NMapScreen, Control>("_pathsContainer");
    internal static readonly AccessTools.FieldRef<NMapScreen, Control> PointsContainer =
        AccessTools.FieldRefAccess<NMapScreen, Control>("_points");
    internal static readonly AccessTools.FieldRef<NMapScreen, Control> BackstopControl =
        AccessTools.FieldRefAccess<NMapScreen, Control>("_backstop");
    internal static readonly AccessTools.FieldRef<NMapScreen, NMapPoint?> StartingPointNode =
        AccessTools.FieldRefAccess<NMapScreen, NMapPoint?>("_startingPointNode");
    internal static readonly AccessTools.FieldRef<NMapScreen, NBossMapPoint?> BossPointNode =
        AccessTools.FieldRefAccess<NMapScreen, NBossMapPoint?>("_bossPointNode");
    internal static readonly AccessTools.FieldRef<NMapScreen, Dictionary<MapCoord, NMapPoint>> MapPointDict =
        AccessTools.FieldRefAccess<NMapScreen, Dictionary<MapCoord, NMapPoint>>("_mapPointDictionary");
    internal static readonly AccessTools.FieldRef<NMapScreen, Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>> PathsDict =
        AccessTools.FieldRefAccess<NMapScreen, Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>>("_paths");
    internal static readonly AccessTools.FieldRef<NMapScreen, Vector2> TargetDragPos =
        AccessTools.FieldRefAccess<NMapScreen, Vector2>("_targetDragPos");

    private static readonly Color MirrorSeaBackstopColor = new(0.03f, 0.02f, 0.08f, 0.92f);
    private static readonly Color VanillaBackstopColor = new(0f, 0f, 0f, 0.85098f);
    private static readonly Color TraveledRiftTint = new("FFE4FF");
    private static readonly Color UntraveledRiftTint = new("DF78FF");
    private static readonly Color TraveledCircleTint = new("F0B4FF");
    private static readonly Color AncientUntravelableTint = new(0.86f, 0.80f, 0.95f, 0.92f);
    private static readonly Vector2 RiftDashSize = new(32f, 16f);

    public static bool IsMirrorSea(NMapScreen screen) => ScreenRunState(screen)?.Act is MirrorSea;

    public static Vector2 GetMapMidCenter(NMapScreen screen)
    {
        Control points = PointsContainer(screen);
        NMapBg mapBg = MapBgContainer(screen);
        float centerX = points.Size.X > 1f ? points.Size.X * 0.5f : 960f;
        // MapBg contains MapTop (1080) + MapMid (1080) + MapBot (1080). MapMid center is at mapBg.Position.Y + 1080 + 540.
        float centerY = mapBg.Position.Y + 1620f;
        return new Vector2(centerX, centerY);
    }

    public static float GetCenterScrollY(NMapScreen screen)
    {
        float screenHeight = screen.Size.Y > 1f ? screen.Size.Y : 1080f;
        float mapMidCenterY = MapBgContainer(screen).Position.Y + 1620f;
        return screenHeight * 0.5f - mapMidCenterY;
    }

    public static void ApplySharedIconToTopBar(NClickableControl owner)
    {
        Texture2D texture = ResourceLoader.Load<Texture2D>(MirrorSea.SharedNodeIconPath);
        TextureRect icon = owner.GetNode<TextureRect>("Icon");
        icon.Texture = texture;
        icon.SelfModulate = Colors.White;
        TextureRect? outline = owner.GetNodeOrNull<TextureRect>("Icon/Outline");
        if (outline != null)
        {
            outline.Texture = texture;
            outline.Visible = false;
        }
    }

    public static void ConfigureWhiteNodeShader(NNormalMapPoint node)
    {
        TextureRect icon = node.GetNode<TextureRect>("%Icon");
        Shader shader = ResourceLoader.Load<Shader>(MirrorSea.MapNodeShaderPath);
        if (icon.Material is not ShaderMaterial sm || sm.Shader != shader)
        {
            sm = new ShaderMaterial { Shader = shader };
            icon.Material = sm;
        }
        sm.SetShaderParameter("map_color", new Color("F6EEFF"));
        sm.SetShaderParameter("ink_tint", new Color("FFFFFF"));
        sm.SetShaderParameter("glow_tint", new Color("E89BFF"));

        TextureRect outline = node.GetNode<TextureRect>("%Outline");
        outline.Modulate = new Color(0.92f, 0.55f, 1.0f, 0.25f);
    }

    public static void ConfigureAncientNode(NAncientMapPoint node, Vector2 center)
    {
        Texture2D sharedIcon = ResourceLoader.Load<Texture2D>(MirrorSea.SharedNodeIconPath);
        const float size = 132f;
        node.CustomMinimumSize = new Vector2(size, size);
        node.Size = new Vector2(size, size);
        node.PivotOffset = new Vector2(size * 0.5f, size * 0.5f);
        node.Position = center - node.PivotOffset;

        TextureRect icon = node.GetNode<TextureRect>("Icon");
        icon.Texture = sharedIcon;
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.PivotOffset = new Vector2(size * 0.5f, size * 0.5f);
        icon.SelfModulate = Colors.White;

        TextureRect? outline = node.GetNodeOrNull<TextureRect>("Icon/Outline");
        if (outline != null)
            outline.Visible = false;

        Control? reticle = node.GetNodeOrNull<Control>("%SelectionReticle");
        if (reticle != null)
        {
            reticle.OffsetLeft = -72f;
            reticle.OffsetTop = -72f;
            reticle.OffsetRight = 72f;
            reticle.OffsetBottom = 72f;
            reticle.PivotOffset = new Vector2(72f, 72f);
        }
    }

    public static void ConfigureBossNode(NBossMapPoint node, Vector2 center)
    {
        Texture2D sharedIcon = ResourceLoader.Load<Texture2D>(MirrorSea.SharedNodeIconPath);
        const float size = 148f;
        node.CustomMinimumSize = new Vector2(size, size);
        node.Size = new Vector2(size, size);
        node.PivotOffset = new Vector2(size * 0.5f, size * 0.5f);
        node.Position = center - node.PivotOffset;

        Node2D spriteContainer = node.GetNode<Node2D>("%SpriteContainer");
        spriteContainer.Position = new Vector2(size * 0.5f, size * 0.5f);

        TextureRect placeholder = node.GetNode<TextureRect>("%PlaceholderImage");
        placeholder.Visible = true;
        placeholder.Texture = sharedIcon;
        placeholder.CustomMinimumSize = new Vector2(size, size);
        placeholder.Size = new Vector2(size, size);
        placeholder.Position = new Vector2(-size * 0.5f, -size * 0.5f);
        placeholder.PivotOffset = new Vector2(size * 0.5f, size * 0.5f);
        placeholder.SelfModulate = Colors.White;
        ApplyBossAuraMaterial(placeholder);

        TextureRect? outline = node.GetNodeOrNull<TextureRect>("%PlaceholderOutline");
        if (outline != null)
            outline.Visible = false;

        Control? reticle = node.GetNodeOrNull<Control>("%SelectionReticle");
        if (reticle != null)
        {
            reticle.OffsetLeft = -78f;
            reticle.OffsetTop = -78f;
            reticle.OffsetRight = 78f;
            reticle.OffsetBottom = 78f;
            reticle.PivotOffset = new Vector2(78f, 78f);
        }
    }

    public static void ApplyBossAuraMaterial(TextureRect placeholder)
    {
        Shader shader = ResourceLoader.Load<Shader>(MirrorSea.BossIconShaderPath);
        if (placeholder.Material is not ShaderMaterial sm || sm.Shader != shader)
        {
            sm = new ShaderMaterial { Shader = shader };
            placeholder.Material = sm;
        }
        sm.SetShaderParameter("boss_aura", new Color("FF3D96"));
        sm.SetShaderParameter("pulse_speed", 2.8f);
        sm.SetShaderParameter("boss_active", 1.0f);
    }

    public static void RebuildHeartRiftPaths(NMapScreen screen, Vector2 mapMidCenter)
    {
        Control pathsContainer = PathsContainer(screen);
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> paths = PathsDict(screen);

        foreach (Node child in pathsContainer.GetChildren())
            child.QueueFree();
        paths.Clear();

        Texture2D dashTexture = ResourceLoader.Load<Texture2D>(MirrorSea.RiftDashTexturePath);
        var additiveMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

        foreach (var (from, to, controlOffset) in MirrorSeaMap.HeartEdges)
        {
            Vector2 p0 = MirrorSeaMap.GetHeartPosition(from, mapMidCenter);
            Vector2 p1 = mapMidCenter + controlOffset;
            Vector2 p2 = MirrorSeaMap.GetHeartPosition(to, mapMidCenter);

            float fromClearance = from == MirrorSeaMap.StartCoord ? 76f : 42f;
            float toClearance = to == MirrorSeaMap.StartCoord ? 76f : 42f;

            List<TextureRect> dashes = CreateCurvedRiftDashes(
                pathsContainer, dashTexture, additiveMat, p0, p1, p2, fromClearance, toClearance);
            List<TextureRect> reversed = [.. dashes];
            reversed.Reverse();

            paths[(from, to)] = dashes;
            paths[(to, from)] = reversed;

            // Alias the 12:00 Ancient edges to BossCoord so the final step into Boss animates along the exact same heart rift.
            if (from == MirrorSeaMap.StartCoord)
                paths[(to, MirrorSeaMap.BossCoord)] = reversed;
            else if (to == MirrorSeaMap.StartCoord)
                paths[(from, MirrorSeaMap.BossCoord)] = dashes;
        }

        RefreshTraveledRiftColors(screen);
    }

    public static void RefreshTraveledRiftColors(NMapScreen screen)
    {
        RunState? runState = ScreenRunState(screen);
        if (runState?.Act is not MirrorSea)
            return;

        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> paths = PathsDict(screen);
        IReadOnlyList<MapCoord> visited = runState.VisitedMapCoords;
        for (int i = 0; i < visited.Count - 1; i++)
        {
            if (!paths.TryGetValue((visited[i], visited[i + 1]), out IReadOnlyList<TextureRect>? dashes))
                continue;

            foreach (TextureRect dash in dashes)
            {
                dash.Modulate = TraveledRiftTint;
                dash.Scale = Vector2.One * 1.24f;
            }
        }
    }

    public static void SyncAncientBossSwap(NMapScreen screen)
    {
        RunState? runState = ScreenRunState(screen);
        if (runState?.Act is not MirrorSea)
            return;

        bool bossPhase = MirrorSeaMap.IsBossPhase(runState);

        if (StartingPointNode(screen) is { } startNode)
        {
            startNode.Visible = !bossPhase;
            startNode.MouseFilter = bossPhase ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Pass;
            if (startNode is NAncientMapPoint ancientPoint)
            {
                TextureRect icon = ancientPoint.GetNode<TextureRect>("Icon");
                icon.SelfModulate = ancientPoint.State is MapPointState.Travelable or MapPointState.Traveled
                    ? Colors.White
                    : AncientUntravelableTint;
            }
        }

        if (BossPointNode(screen) is { } bossNode)
        {
            bossNode.Visible = bossPhase;
            bossNode.MouseFilter = bossPhase ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Ignore;
            TextureRect placeholder = bossNode.GetNode<TextureRect>("%PlaceholderImage");
            placeholder.SelfModulate = Colors.White;
        }

        RefreshTraveledRiftColors(screen);
    }

    public static void ApplyBackstopTint(NMapScreen screen, bool mirrorSea)
    {
        if (BackstopControl(screen) is ColorRect rect)
            rect.Color = mirrorSea ? MirrorSeaBackstopColor : VanillaBackstopColor;
    }

    private static List<TextureRect> CreateCurvedRiftDashes(
        Control parent,
        Texture2D dashTex,
        CanvasItemMaterial additiveMat,
        Vector2 p0,
        Vector2 p1,
        Vector2 p2,
        float startClearance,
        float endClearance)
    {
        // Subdivide curve into dense polyline to place rift dashes at uniform arc-length intervals.
        const int samples = 48;
        Vector2[] pts = new Vector2[samples + 1];
        float[] cumLen = new float[samples + 1];
        for (int i = 0; i <= samples; i++)
        {
            float t = (float)i / samples;
            float mt = 1f - t;
            pts[i] = mt * mt * p0 + 2f * mt * t * p1 + t * t * p2;
            if (i > 0)
                cumLen[i] = cumLen[i - 1] + pts[i].DistanceTo(pts[i - 1]);
        }

        float totalLen = cumLen[samples];
        float usableStart = startClearance;
        float usableEnd = Math.Max(usableStart + 1f, totalLen - endClearance);
        float usableLen = usableEnd - usableStart;
        int dashCount = Math.Max(3, (int)MathF.Round(usableLen / 30f));

        List<TextureRect> list = new(dashCount);
        for (int k = 0; k < dashCount; k++)
        {
            float frac = dashCount == 1 ? 0.5f : (float)k / (dashCount - 1);
            float targetDist = Mathf.Lerp(usableStart, usableEnd, frac);

            int idx = 1;
            while (idx < samples && cumLen[idx] < targetDist)
                idx++;

            float segLen = Math.Max(0.001f, cumLen[idx] - cumLen[idx - 1]);
            float localT = Mathf.Clamp((targetDist - cumLen[idx - 1]) / segLen, 0f, 1f);
            Vector2 pos = pts[idx - 1].Lerp(pts[idx], localT);
            Vector2 tangent = (pts[idx] - pts[idx - 1]).Normalized();

            var dash = new TextureRect
            {
                Texture = dashTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = RiftDashSize,
                PivotOffset = RiftDashSize * 0.5f,
                Position = pos - RiftDashSize * 0.5f,
                Rotation = tangent.Angle(),
                Modulate = UntraveledRiftTint,
                Material = additiveMat,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            parent.AddChild(dash);
            list.Add(dash);
        }

        return list;
    }
}

public sealed class MirrorSeaMapLayoutPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_layout";
    public static string Description => "Arrange Mirror Sea nodes in a heart ring around the vortex center with curved pink-purple rift paths";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NMapScreen), nameof(NMapScreen.SetMap), [typeof(ActMap), typeof(ulong), typeof(bool)])];

    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        bool isMirror = MirrorSeaMapVisuals.IsMirrorSea(__instance);
        MirrorSeaMapVisuals.ApplyBackstopTint(__instance, isMirror);
        if (!isMirror)
            return;

        Vector2 center = MirrorSeaMapVisuals.GetMapMidCenter(__instance);
        Dictionary<MapCoord, NMapPoint> dict = MirrorSeaMapVisuals.MapPointDict(__instance);

        foreach (var (coord, node) in dict)
        {
            Vector2 nodeCenter = MirrorSeaMap.GetHeartPosition(coord, center);
            if (node is NNormalMapPoint normal)
            {
                normal.Position = nodeCenter - normal.PivotOffset;
                normal.SetAngle(0f);
                MirrorSeaMapVisuals.ConfigureWhiteNodeShader(normal);
            }
            else if (node is NAncientMapPoint ancient)
            {
                MirrorSeaMapVisuals.ConfigureAncientNode(ancient, nodeCenter);
            }
            else if (node is NBossMapPoint boss)
            {
                MirrorSeaMapVisuals.ConfigureBossNode(boss, nodeCenter);
            }
        }

        MirrorSeaMapVisuals.RebuildHeartRiftPaths(__instance, center);
        MirrorSeaMapVisuals.SyncAncientBossSwap(__instance);
    }
}

public sealed class MirrorSeaMapStateVisualPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_state_visuals";
    public static string Description => "Swap the 12:00 Ancient icon into the pulsing Boss icon once the Mirror Sea loop completes";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NMapScreen), "RecalculateTravelability"),
        new(typeof(NMapScreen), nameof(NMapScreen.RefreshAllPointVisuals))
    ];

    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        if (MirrorSeaMapVisuals.IsMirrorSea(__instance))
            MirrorSeaMapVisuals.SyncAncientBossSwap(__instance);
    }
}

public sealed class MirrorSeaMapRowScrollPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_row_scroll";
    public static string Description => "Center Mirror Sea map scroll position on any row query";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMapScreen), "GetRowScrollPos", [typeof(int)])];

    [HarmonyPrefix]
    public static bool Prefix(NMapScreen __instance, ref float __result)
    {
        if (!MirrorSeaMapVisuals.IsMirrorSea(__instance))
            return true;

        __result = MirrorSeaMapVisuals.GetCenterScrollY(__instance);
        return false;
    }
}

public sealed class MirrorSeaMapStartAnimPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_start_anim";
    public static string Description => "Open the circular Mirror Sea vortex centered without vertical start-of-act panning";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMapScreen), "StartOfActAnim")];

    [HarmonyPrefix]
    public static bool Prefix(NMapScreen __instance, ref Task __result)
    {
        if (!MirrorSeaMapVisuals.IsMirrorSea(__instance))
            return true;

        float centerY = MirrorSeaMapVisuals.GetCenterScrollY(__instance);
        Vector2 target = new(0f, centerY);
        MirrorSeaMapVisuals.MapContainer(__instance).Position = target;
        MirrorSeaMapVisuals.TargetDragPos(__instance) = target;
        __result = Task.CompletedTask;
        return false;
    }
}

public sealed class MirrorSeaMapCanScrollPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_can_scroll";
    public static string Description => "Disable vertical scrolling on the single-screen circular Mirror Sea vortex map";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMapScreen), "CanScroll")];

    [HarmonyPrefix]
    public static bool Prefix(NMapScreen __instance, ref bool __result)
    {
        if (!MirrorSeaMapVisuals.IsMirrorSea(__instance))
            return true;

        __result = false;
        return false;
    }
}

public sealed class MirrorSeaMapUpdateScrollPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_update_scroll";
    public static string Description => "Keep the circular Mirror Sea vortex locked at viewport center during scroll updates";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMapScreen), "UpdateScrollPosition", [typeof(double)])];

    [HarmonyPrefix]
    public static bool Prefix(NMapScreen __instance)
    {
        if (!MirrorSeaMapVisuals.IsMirrorSea(__instance))
            return true;

        float centerY = MirrorSeaMapVisuals.GetCenterScrollY(__instance);
        Vector2 target = new(0f, centerY);
        MirrorSeaMapVisuals.MapContainer(__instance).Position = target;
        MirrorSeaMapVisuals.TargetDragPos(__instance) = target;
        return false;
    }
}

public sealed class MirrorSeaMapOpenPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_open";
    public static string Description => "Snap Mirror Sea map screen to viewport center and sync backstop and Ancient/Boss visuals on open";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMapScreen), nameof(NMapScreen.Open), [typeof(bool)])];

    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        bool isMirror = MirrorSeaMapVisuals.IsMirrorSea(__instance);
        MirrorSeaMapVisuals.ApplyBackstopTint(__instance, isMirror);
        if (!isMirror)
            return;

        float centerY = MirrorSeaMapVisuals.GetCenterScrollY(__instance);
        Vector2 target = new(0f, centerY);
        MirrorSeaMapVisuals.MapContainer(__instance).Position = target;
        MirrorSeaMapVisuals.TargetDragPos(__instance) = target;
        MirrorSeaMapVisuals.SyncAncientBossSwap(__instance);
    }
}

public sealed class MirrorSeaBossMapPointPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NBossMapPoint, EncounterModel> BossEncounterRef =
        AccessTools.FieldRefAccess<NBossMapPoint, EncounterModel>("_bossEncounter");
    private static readonly AccessTools.FieldRef<NBossMapPoint, bool> UsesSpineRef =
        AccessTools.FieldRefAccess<NBossMapPoint, bool>("_usesSpine");
    private static readonly AccessTools.FieldRef<NBossMapPoint, Node2D> SpriteContainerRef =
        AccessTools.FieldRefAccess<NBossMapPoint, Node2D>("_spriteContainer");
    private static readonly AccessTools.FieldRef<NBossMapPoint, Node2D> SpineSpriteRef =
        AccessTools.FieldRefAccess<NBossMapPoint, Node2D>("_spineSprite");
    private static readonly AccessTools.FieldRef<NBossMapPoint, TextureRect> PlaceholderImageRef =
        AccessTools.FieldRefAccess<NBossMapPoint, TextureRect>("_placeholderImage");
    private static readonly AccessTools.FieldRef<NBossMapPoint, TextureRect> PlaceholderOutlineRef =
        AccessTools.FieldRefAccess<NBossMapPoint, TextureRect>("_placeholderOutline");
    private static readonly MethodInfo ConnectSignalsMethod =
        AccessTools.Method(typeof(NClickableControl), "ConnectSignals");

    public static string PatchId => "nagato_mirror_sea_boss_map_point";
    public static string Description => "Reuse the single shared Nagato META icon on the Mirror Sea Boss map node without a duplicate outline texture";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NBossMapPoint), nameof(NBossMapPoint._Ready)),
        new(typeof(NBossMapPoint), "RefreshColorInstantly")
    ];

    [HarmonyPrefix]
    public static bool Prefix(NBossMapPoint __instance, MethodBase __originalMethod)
    {
        if (BossEncounterRef(__instance) is not MirrorSeaBossEncounter)
            return true;

        if (__originalMethod.Name == nameof(NBossMapPoint._Ready))
        {
            ConnectSignalsMethod.Invoke(__instance, null);
            __instance.Disable();
            SpriteContainerRef(__instance) = __instance.GetNode<Node2D>("%SpriteContainer");
            Node2D spine = __instance.GetNode<Node2D>("%SpineSprite");
            SpineSpriteRef(__instance) = spine;
            UsesSpineRef(__instance) = false;
            spine.Visible = false;

            TextureRect placeholder = __instance.GetNode<TextureRect>("%PlaceholderImage");
            TextureRect outline = __instance.GetNode<TextureRect>("%PlaceholderOutline");
            PlaceholderImageRef(__instance) = placeholder;
            PlaceholderOutlineRef(__instance) = outline;

            placeholder.Visible = true;
            placeholder.Texture = ResourceLoader.Load<Texture2D>(MirrorSea.SharedNodeIconPath);
            placeholder.SelfModulate = Colors.White;
            MirrorSeaMapVisuals.ApplyBossAuraMaterial(placeholder);
            outline.Visible = false;
            return false;
        }

        // RefreshColorInstantly: keep the shared portrait vibrant white while pulsing aura signals Boss state.
        if (PlaceholderImageRef(__instance) is { } img)
            img.SelfModulate = Colors.White;
        if (PlaceholderOutlineRef(__instance) is { } ol)
            ol.Visible = false;
        return false;
    }
}

public sealed class MirrorSeaAncientMapPointPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NAncientMapPoint, AncientEventModel> AncientRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, AncientEventModel>("_ancient");
    private static readonly AccessTools.FieldRef<NAncientMapPoint, TextureRect> IconRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, TextureRect>("_icon");
    private static readonly AccessTools.FieldRef<NAncientMapPoint, TextureRect> OutlineRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, TextureRect>("_outline");

    public static string PatchId => "nagato_mirror_sea_ancient_map_point";
    public static string Description => "Keep the shared Nagato META Ancient medallion crisp and bright on the dark Mirror Sea map";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NAncientMapPoint), "RefreshColorInstantly"),
        new(typeof(NAncientMapPoint), "AnimHover"),
        new(typeof(NAncientMapPoint), "AnimUnhover"),
        new(typeof(NAncientMapPoint), nameof(NAncientMapPoint.OnSelected))
    ];

    [HarmonyPostfix]
    public static void Postfix(NAncientMapPoint __instance)
    {
        if (AncientRef(__instance) is not NagatoMetaAncient)
            return;

        if (IconRef(__instance) is { } icon)
        {
            icon.SelfModulate = __instance.State is MapPointState.Travelable or MapPointState.Traveled
                ? Colors.White
                : new Color(0.86f, 0.80f, 0.95f, 0.92f);
        }

        if (OutlineRef(__instance) is { } outline)
            outline.Visible = false;
    }
}

public sealed class MirrorSeaNormalMapPointPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NMapPoint, IRunState> RunStateRef =
        AccessTools.FieldRefAccess<NMapPoint, IRunState>("_runState");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, TextureRect> IconRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, TextureRect>("_icon");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, TextureRect> OutlineRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, TextureRect>("_outline");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, NMapCircleVfx?> CircleVfxRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, NMapCircleVfx?>("_circleVfx");

    public static string PatchId => "nagato_mirror_sea_normal_map_point";
    public static string Description => "Render Mirror Sea map icons in luminous white and keep unknown icon lookups order-independent";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NNormalMapPoint), "UpdateIcon"),
        new(typeof(NNormalMapPoint), "RefreshColorInstantly"),
        new(typeof(NNormalMapPoint), "ShowCircleVfx", [typeof(bool)])
    ];

    [HarmonyPrefix]
    public static bool Prefix(NNormalMapPoint __instance, MethodBase __originalMethod)
    {
        if (__originalMethod.Name != "UpdateIcon")
            return true;

        if (RunStateRef(__instance)?.Act is not MirrorSea
            || __instance.Point.PointType != MapPointType.Unknown
            || __instance.State != MapPointState.Traveled)
        {
            return true;
        }

        // Mirror Sea '?' rooms are always Event rooms; bypass row-indexed history lookup so counter-clockwise traversal never fails.
        IconRef(__instance).Texture = ResourceLoader.Load<Texture2D>(
            NNormalMapPoint.UnknownIconPath(RoomType.Event), null, ResourceLoader.CacheMode.Reuse);
        OutlineRef(__instance).Texture = ResourceLoader.Load<Texture2D>(
            NNormalMapPoint.UnknownOutlinePath(RoomType.Event), null, ResourceLoader.CacheMode.Reuse);
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(NNormalMapPoint __instance, MethodBase __originalMethod)
    {
        if (RunStateRef(__instance)?.Act is not MirrorSea)
            return;

        if (__originalMethod.Name == "RefreshColorInstantly")
        {
            MirrorSeaMapVisuals.ConfigureWhiteNodeShader(__instance);
            TextureRect icon = IconRef(__instance);
            icon.SelfModulate = __instance.State switch
            {
                MapPointState.Traveled => Colors.White,
                MapPointState.Travelable => Colors.White,
                _ => new Color(0.86f, 0.80f, 0.96f, 0.72f)
            };
            OutlineRef(__instance).Modulate = __instance.State == MapPointState.Travelable
                ? new Color(0.95f, 0.62f, 1.0f, 0.45f)
                : new Color(0.75f, 0.45f, 0.92f, 0.16f);
        }
        else if (__originalMethod.Name == "ShowCircleVfx" && CircleVfxRef(__instance) is { } circle)
        {
            circle.Modulate = new Color("F0B4FF");
        }
    }
}

public sealed class MirrorSeaTopBarBossPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NTopBarBossIcon, IRunState> RunState =
        AccessTools.FieldRefAccess<NTopBarBossIcon, IRunState>("_runState");

    public static string PatchId => "nagato_mirror_sea_top_bar_boss";
    public static string Description => "Display the shared Nagato META icon and localized hovertip on the TopBar Boss icon in Mirror Sea";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NTopBarBossIcon), nameof(NTopBarBossIcon.RefreshBossIcon)),
        new(typeof(NTopBarBossIcon), "OnFocus")
    ];

    [HarmonyPrefix]
    public static bool Prefix(NTopBarBossIcon __instance, MethodBase __originalMethod)
    {
        if (RunState(__instance)?.Act is not MirrorSea)
            return true;

        if (__originalMethod.Name == nameof(NTopBarBossIcon.RefreshBossIcon))
        {
            MirrorSeaMapVisuals.ApplySharedIconToTopBar(__instance);
            __instance.GetNodeOrNull<Control>("Icon/SecondBossIcon")?.Hide();
        }
        else
        {
            LocString name = new("acts", MirrorSea.BossTitleKey);
            LocString title = new("static_hover_tips", "BOSS.title");
            LocString description = new("static_hover_tips", "BOSS.description");
            title.Add("BossName", name);
            description.Add("BossName", name);
            HoverTip tip = new(title, description);
            NHoverTipSet.CreateAndShow(__instance, tip)?.SetGlobalPosition(
                __instance.GetNode<TextureRect>("Icon").GlobalPosition + new Vector2(0f, __instance.Size.Y + 20f));
        }

        return false;
    }
}

public sealed class MirrorSeaTopBarRoomPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NTopBarRoomIcon, IRunState> RunState =
        AccessTools.FieldRefAccess<NTopBarRoomIcon, IRunState>("_runState");

    public static string PatchId => "nagato_mirror_sea_top_bar_room";
    public static string Description => "Use the shared Nagato META icon on the TopBar current-room indicator for Mirror Sea Ancient and Boss rooms";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NTopBarRoomIcon), "UpdateIcon")];

    [HarmonyPostfix]
    public static void Postfix(NTopBarRoomIcon __instance)
    {
        IRunState? run = RunState(__instance);
        if (run?.Act is not MirrorSea)
            return;

        bool isAncientOrBoss = run.CurrentMapPoint?.PointType is MapPointType.Ancient or MapPointType.Boss
            && run.BaseRoom is { IsVictoryRoom: false };
        if (isAncientOrBoss)
            MirrorSeaMapVisuals.ApplySharedIconToTopBar(__instance);
    }
}
