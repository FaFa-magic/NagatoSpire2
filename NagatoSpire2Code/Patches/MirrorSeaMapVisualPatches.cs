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

#if STS2_111
namespace NagatoSpire2.NagatoSpire2Code.Patches;
#else
namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;
#endif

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
    internal static readonly Color TraveledCircleTint = new("F8F2FF");
    private static readonly Color AncientUntravelableTint = new(0.86f, 0.80f, 0.95f, 0.92f);
    private static readonly Vector2 RiftDashSize = new(32f, 16f);

    public static bool IsMirrorSea(NMapScreen screen) => ScreenRunState(screen)?.Act is MirrorSea;

    public static void SyncRiftMarkers(NMapScreen screen)
    {
        if (ScreenRunState(screen) is not { Act.Index: 1 } run)
            return;

        var coords = MirrorSeaRun.GetRiftMarkers(run);
        ShaderMaterial? material = null;
        foreach (var (coord, node) in MapPointDict(screen))
        {
            if (node is not NNormalMapPoint)
                continue;

            var marker = node.GetNodeOrNull<ColorRect>("MirrorSeaRift");
            if (!coords.Contains(coord))
            {
                marker?.QueueFree();
                continue;
            }
            if (marker != null)
                continue;

            material ??= new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(MirrorSea.RiftMarkerShaderPath) };
            var size = new Vector2(72, 72);
            marker = new ColorRect
            {
                Name = "MirrorSeaRift",
                Size = size,
                Position = node.PivotOffset - new Vector2(35, 35) - size * 0.5f,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Material = material
            };
            node.AddChild(marker);
            node.MoveChild(marker, 0);
        }
    }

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
        sm.SetShaderParameter("initial_color", new Color(0.705882f, 0.615686f, 0.537255f));
        sm.SetShaderParameter("map_color", new Color("F8F2FF"));
        sm.SetShaderParameter("ink_tint", new Color("FFFDFF"));
        sm.SetShaderParameter("fill_tint", new Color(0.14f, 0.08f, 0.26f, 0.72f));
        sm.SetShaderParameter("glow_tint", new Color("F0CCFF"));

        TextureRect outline = node.GetNode<TextureRect>("%Outline");
        outline.Modulate = node.State == MapPointState.Travelable
            ? new Color(0.96f, 0.68f, 1.0f, 0.52f)
            : new Color(0.86f, 0.64f, 1.0f, 0.24f);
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
    public static string Description => "Mark the paths to the rift and arrange the Mirror Sea nodes around the vortex";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NMapScreen), nameof(NMapScreen.SetMap), [typeof(ActMap), typeof(ulong), typeof(bool)])];

    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        bool isMirror = MirrorSeaMapVisuals.IsMirrorSea(__instance);
        MirrorSeaMapVisuals.ApplyBackstopTint(__instance, isMirror);
        if (!isMirror)
        {
            MirrorSeaMapVisuals.SyncRiftMarkers(__instance);
            return;
        }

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
    public static string Description => "Refresh the rift markers and swap the Mirror Sea Ancient and Boss icons";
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
        else
            MirrorSeaMapVisuals.SyncRiftMarkers(__instance);
    }
}

#if !STS2_111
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

#endif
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
#if STS2_111
    private static readonly AccessTools.FieldRef<NBossMapPoint, ActModel> ActRef =
        AccessTools.FieldRefAccess<NBossMapPoint, ActModel>("_act");
    private static EncounterModel? BossEncounterRef(NBossMapPoint node) => ActRef(node)?.BossEncounter;
#else
    private static readonly AccessTools.FieldRef<NBossMapPoint, EncounterModel> BossEncounterRef =
        AccessTools.FieldRefAccess<NBossMapPoint, EncounterModel>("_bossEncounter");
#endif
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
    private static readonly AccessTools.FieldRef<NBossMapPoint, Tween?> HoverTweenRef =
        AccessTools.FieldRefAccess<NBossMapPoint, Tween?>("_hoverTween");
    private static readonly MethodInfo ConnectSignalsMethod =
        AccessTools.Method(typeof(NClickableControl), "ConnectSignals");

    private static readonly Color BossHoverTint = new(0.76f, 0.72f, 0.82f, 1.0f);
    private static readonly Color BossPressTint = new(0.68f, 0.64f, 0.75f, 1.0f);

    public static string PatchId => "nagato_mirror_sea_boss_map_point";
    public static string Description => "Reuse the single shared Nagato META icon on the Mirror Sea Boss map node with clean hover/unhover tinting";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NBossMapPoint), nameof(NBossMapPoint._Ready)),
        new(typeof(NBossMapPoint), "RefreshColorInstantly"),
        new(typeof(NBossMapPoint), "OnFocus"),
        new(typeof(NBossMapPoint), "OnUnfocus"),
        new(typeof(NBossMapPoint), "OnPress")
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

        if (__originalMethod.Name == "RefreshColorInstantly")
        {
            if (PlaceholderImageRef(__instance) is { } img)
                img.SelfModulate = Colors.White;
            if (PlaceholderOutlineRef(__instance) is { } ol)
                ol.Visible = false;
            return false;
        }

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(NBossMapPoint __instance, MethodBase __originalMethod)
    {
        if (BossEncounterRef(__instance) is not MirrorSeaBossEncounter)
            return;

        TextureRect? img = PlaceholderImageRef(__instance);
        Node2D? container = SpriteContainerRef(__instance);
        if (img == null || container == null)
            return;

        if (__originalMethod.Name == "OnFocus")
        {
            HoverTweenRef(__instance)?.Kill();
            Tween tween = __instance.CreateTween().SetParallel();
            HoverTweenRef(__instance) = tween;
            tween.TweenProperty(container, "scale", Vector2.One * 1.08f, 0.05);
            tween.TweenProperty(img, "self_modulate", BossHoverTint, 0.05);
        }
        else if (__originalMethod.Name == "OnUnfocus")
        {
            HoverTweenRef(__instance)?.Kill();
            Tween tween = __instance.CreateTween().SetParallel();
            HoverTweenRef(__instance) = tween;
            tween.TweenProperty(container, "scale", Vector2.One, 0.35)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            tween.TweenProperty(img, "self_modulate", Colors.White, 0.35)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        }
        else if (__originalMethod.Name == "OnPress" && __instance.State == MapPointState.Travelable)
        {
            HoverTweenRef(__instance)?.Kill();
            Tween tween = __instance.CreateTween().SetParallel();
            HoverTweenRef(__instance) = tween;
            tween.TweenProperty(container, "scale", Vector2.One * 0.96f, 0.2)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            tween.TweenProperty(img, "self_modulate", BossPressTint, 0.2);
        }
    }
}

public sealed class MirrorSeaAncientMapPointPatch : IPatchMethod
{
#if STS2_111
    private static readonly AccessTools.FieldRef<NMapPoint, IRunState> RunStateRef =
        AccessTools.FieldRefAccess<NMapPoint, IRunState>("_runState");
    private static AncientEventModel? AncientRef(NAncientMapPoint node) => RunStateRef(node)?.Act.Ancient;
#else
    private static readonly AccessTools.FieldRef<NAncientMapPoint, AncientEventModel> AncientRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, AncientEventModel>("_ancient");
#endif
    private static readonly AccessTools.FieldRef<NAncientMapPoint, TextureRect> IconRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, TextureRect>("_icon");
    private static readonly AccessTools.FieldRef<NAncientMapPoint, TextureRect> OutlineRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, TextureRect>("_outline");
    private static readonly AccessTools.FieldRef<NAncientMapPoint, Tween?> TweenRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, Tween?>("_tween");

    private static readonly Color RestUntravelableTint = new(0.86f, 0.80f, 0.95f, 0.92f);
    private static readonly Color HoverTint = new(0.76f, 0.72f, 0.82f, 1.0f);
    private static readonly Color PressTint = new(0.68f, 0.64f, 0.75f, 1.0f);

    public static string PatchId => "nagato_mirror_sea_ancient_map_point";
    public static string Description => "Replace dark vanilla tweens on the Nagato META Ancient node with moderate hover darkening and full restore on unhover";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NAncientMapPoint), "RefreshColorInstantly"),
        new(typeof(NAncientMapPoint), "AnimHover"),
        new(typeof(NAncientMapPoint), "AnimUnhover"),
        new(typeof(NAncientMapPoint), "AnimPressDown"),
        new(typeof(NAncientMapPoint), nameof(NAncientMapPoint.OnSelected))
    ];

    private static Color GetRestColor(NAncientMapPoint node) =>
        node.State is MapPointState.Travelable or MapPointState.Traveled ? Colors.White : RestUntravelableTint;

    [HarmonyPrefix]
    public static bool Prefix(NAncientMapPoint __instance, MethodBase __originalMethod)
    {
        if (AncientRef(__instance) is not NagatoMetaAncient)
            return true;

        TextureRect? icon = IconRef(__instance);
        TextureRect? outline = OutlineRef(__instance);
        if (outline != null)
            outline.Visible = false;
        if (icon == null)
            return false;

        switch (__originalMethod.Name)
        {
            case "RefreshColorInstantly":
                TweenRef(__instance)?.Kill();
                icon.SelfModulate = GetRestColor(__instance);
                return false;

            case "AnimHover":
            {
                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One * 1.1f, 0.05);
                tween.TweenProperty(icon, "self_modulate", HoverTint, 0.05);
                return false;
            }

            case "AnimUnhover":
            {
                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One, 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(icon, "self_modulate", GetRestColor(__instance), 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                return false;
            }

            case "AnimPressDown":
            {
                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One * 0.92f, 0.2)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(icon, "self_modulate", PressTint, 0.2);
                return false;
            }

            case nameof(NAncientMapPoint.OnSelected):
            {
                __instance.State = MapPointState.Traveled;
                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One, 0.3)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
                tween.TweenProperty(icon, "self_modulate", Colors.White, 0.3)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                return false;
            }

            default:
                return true;
        }
    }
}

public sealed class MirrorSeaNormalMapPointPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NMapPoint, IRunState> RunStateRef =
        AccessTools.FieldRefAccess<NMapPoint, IRunState>("_runState");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, Control> IconContainerRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, Control>("_iconContainer");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, TextureRect> IconRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, TextureRect>("_icon");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, TextureRect> QuestIconRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, TextureRect>("_questIcon");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, TextureRect> OutlineRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, TextureRect>("_outline");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, NMapCircleVfx?> CircleVfxRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, NMapCircleVfx?>("_circleVfx");
    private static readonly AccessTools.FieldRef<NNormalMapPoint, Tween?> TweenRef =
        AccessTools.FieldRefAccess<NNormalMapPoint, Tween?>("_tween");

    private static readonly Color RestUntravelableColor = new(0.95f, 0.91f, 1.0f, 0.88f);
    private static readonly Color HoverIconColor = new(0.74f, 0.70f, 0.82f, 1.0f);
    private static readonly Color PressIconColor = new(0.64f, 0.60f, 0.72f, 1.0f);
    private static readonly Color TravelableOutlineColor = new(0.96f, 0.68f, 1.0f, 0.52f);
    private static readonly Color RestOutlineColor = new(0.86f, 0.64f, 1.0f, 0.24f);
    private static readonly Color HoverOutlineColor = new(1.0f, 0.88f, 1.0f, 0.85f);

    public static string PatchId => "nagato_mirror_sea_normal_map_point";
    public static string Description => "Render Mirror Sea map icons in luminous white with smooth moderate hover darkening and full restore on unhover";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NNormalMapPoint), "UpdateIcon"),
        new(typeof(NNormalMapPoint), "RefreshColorInstantly"),
        new(typeof(NNormalMapPoint), "AnimHover"),
        new(typeof(NNormalMapPoint), "AnimUnhover"),
        new(typeof(NNormalMapPoint), "AnimPressDown"),
        new(typeof(NNormalMapPoint), nameof(NNormalMapPoint.OnSelected)),
        new(typeof(NNormalMapPoint), "ShowCircleVfx", [typeof(bool)])
    ];

    private static Color GetRestIconColor(NNormalMapPoint node) =>
        node.State is MapPointState.Traveled or MapPointState.Travelable ? Colors.White : RestUntravelableColor;

    private static Color GetRestOutlineColor(NNormalMapPoint node) =>
        node.State == MapPointState.Travelable ? TravelableOutlineColor : RestOutlineColor;

    [HarmonyPrefix]
    public static bool Prefix(NNormalMapPoint __instance, MethodBase __originalMethod)
    {
        if (RunStateRef(__instance)?.Act is not MirrorSea)
            return true;

        switch (__originalMethod.Name)
        {
            case "UpdateIcon":
                if (__instance.Point.PointType != MapPointType.Unknown || __instance.State != MapPointState.Traveled)
                    return true;

                // Mirror Sea '?' rooms are always Event rooms; bypass row-indexed history lookup so counter-clockwise traversal never fails.
#if STS2_111
                IconRef(__instance).Texture = ResourceLoader.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/map/icons/map_unknown.tres");
                OutlineRef(__instance).Texture = ResourceLoader.Load<Texture2D>("res://images/atlases/compressed.sprites/map/map_unknown_outline.tres");
#else
                IconRef(__instance).Texture = ResourceLoader.Load<Texture2D>(
                    NNormalMapPoint.UnknownIconPath(RoomType.Event), null, ResourceLoader.CacheMode.Reuse);
                OutlineRef(__instance).Texture = ResourceLoader.Load<Texture2D>(
                    NNormalMapPoint.UnknownOutlinePath(RoomType.Event), null, ResourceLoader.CacheMode.Reuse);
#endif
                return false;

            case "AnimHover":
            {
                TextureRect icon = IconRef(__instance);
                TextureRect quest = QuestIconRef(__instance);
                TextureRect outline = OutlineRef(__instance);

                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One * 1.45f, 0.05);
                tween.TweenProperty(quest, "scale", Vector2.One * 1.45f, 0.05);
                tween.TweenProperty(icon, "self_modulate", HoverIconColor, 0.05);
                if (__instance.State == MapPointState.Travelable)
                    tween.TweenProperty(outline, "modulate", HoverOutlineColor, 0.05);
                return false;
            }

            case "AnimUnhover":
            {
                TextureRect icon = IconRef(__instance);
                TextureRect quest = QuestIconRef(__instance);
                TextureRect outline = OutlineRef(__instance);

                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One, 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(quest, "scale", Vector2.One, 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(icon, "self_modulate", GetRestIconColor(__instance), 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(outline, "modulate", GetRestOutlineColor(__instance), 0.35)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                return false;
            }

            case "AnimPressDown":
            {
                TextureRect icon = IconRef(__instance);
                TextureRect quest = QuestIconRef(__instance);
                TextureRect outline = OutlineRef(__instance);

                TweenRef(__instance)?.Kill();
                Tween tween = __instance.CreateTween().SetParallel();
                TweenRef(__instance) = tween;
                tween.TweenProperty(icon, "scale", Vector2.One * 0.9f, 0.2)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(quest, "scale", Vector2.One * 0.9f, 0.2)
                    .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
                tween.TweenProperty(icon, "self_modulate", PressIconColor, 0.2);
                tween.TweenProperty(outline, "modulate", GetRestOutlineColor(__instance), 0.2);
                return false;
            }

            default:
                return true;
        }
    }

    private static void ApplyTraveledCircleLightTint(NMapCircleVfx? circle)
    {
        if (circle == null)
            return;

        // map_circle_vfx.tscn bakes dark ink modulate (0.14, 0.12, 0.10) onto its child TextureRect,
        // while the parent NMapCircleVfx animates modulate:a (0 -> 0.95). Retint the child TextureRect
        // directly to pale white so the brush circle renders bright without clobbering the fade-in alpha.
        if (circle.GetNodeOrNull<TextureRect>("TextureRect") is { } image)
        {
            image.Modulate = MirrorSeaMapVisuals.TraveledCircleTint;
            image.SelfModulate = Colors.White;
        }
        circle.Modulate = new Color(1f, 1f, 1f, circle.Modulate.A);
    }

    [HarmonyPostfix]
    public static void Postfix(NNormalMapPoint __instance, MethodBase __originalMethod)
    {
        if (RunStateRef(__instance)?.Act is not MirrorSea)
            return;

        if (__originalMethod.Name == "RefreshColorInstantly")
        {
            MirrorSeaMapVisuals.ConfigureWhiteNodeShader(__instance);
            IconRef(__instance).SelfModulate = GetRestIconColor(__instance);
            OutlineRef(__instance).Modulate = GetRestOutlineColor(__instance);
            ApplyTraveledCircleLightTint(CircleVfxRef(__instance));
        }
        else if (__originalMethod.Name == nameof(NNormalMapPoint.OnSelected))
        {
            TweenRef(__instance)?.Kill();
            Tween tween = __instance.CreateTween().SetParallel();
            TweenRef(__instance) = tween;
            tween.TweenProperty(IconContainerRef(__instance), "scale", Vector2.One, 0.3)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            tween.TweenProperty(IconRef(__instance), "scale", Vector2.One, 0.3)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
            tween.TweenProperty(QuestIconRef(__instance), "scale", Vector2.One, 0.3)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
            tween.TweenProperty(IconRef(__instance), "self_modulate", Colors.White, 0.3)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            tween.TweenProperty(OutlineRef(__instance), "modulate", RestOutlineColor, 0.3)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            ApplyTraveledCircleLightTint(CircleVfxRef(__instance));
        }
        else if (__originalMethod.Name == "ShowCircleVfx")
        {
            ApplyTraveledCircleLightTint(CircleVfxRef(__instance));
        }
    }
}

public sealed class MirrorSeaTopBarBossPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NTopBarBossIcon, IRunState> RunState =
        AccessTools.FieldRefAccess<NTopBarBossIcon, IRunState>("_runState");
    private static readonly AccessTools.FieldRef<NTopBarBossIcon, TextureRect?> BossIconOutline =
        AccessTools.FieldRefAccess<NTopBarBossIcon, TextureRect?>("_bossIconOutline");
    private static readonly AccessTools.FieldRef<NTopBarBossIcon, TextureRect?> SecondBossIcon =
        AccessTools.FieldRefAccess<NTopBarBossIcon, TextureRect?>("_secondBossIcon");
    private static readonly AccessTools.FieldRef<NTopBarBossIcon, TextureRect?> SecondBossIconOutline =
        AccessTools.FieldRefAccess<NTopBarBossIcon, TextureRect?>("_secondBossIconOutline");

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
        IRunState? runState = RunState(__instance);
        if (runState?.Act is not MirrorSea)
        {
            // Restore the native boss icon outline when transitioning out of Mirror Sea into Act 3 (Glory).
            if (__originalMethod.Name == nameof(NTopBarBossIcon.RefreshBossIcon)
                && runState?.CurrentRoom?.IsVictoryRoom != true)
            {
                if (BossIconOutline(__instance) is { } outline)
                    outline.Visible = true;
                if (SecondBossIconOutline(__instance) is { } secondOutline
                    && runState?.Act.SecondBossEncounter != null)
                {
                    secondOutline.Visible = true;
                }
            }
            return true;
        }

        if (__originalMethod.Name == nameof(NTopBarBossIcon.RefreshBossIcon))
        {
            MirrorSeaMapVisuals.ApplySharedIconToTopBar(__instance);
            SecondBossIcon(__instance)?.Hide();
            SecondBossIconOutline(__instance)?.Hide();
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
