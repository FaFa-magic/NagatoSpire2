using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public sealed class MirrorSeaMap : ActMap
{
    public const int RingNodeCount = 7;
    public const int TotalFloorCount = 9; // Ancient + 7 ring nodes + Boss
    public const int GridRowCount = 9;    // Row 8 intentionally empty so row 7 never triggers vanilla row==RowCount-1 boss unlock

    public static readonly MapCoord StartCoord = new(3, 0);
    public static readonly MapCoord RightRestCoord = new(5, 1);
    public static readonly MapCoord RightEliteCoord = new(6, 2);
    public static readonly MapCoord RightEventCoord = new(5, 3);
    public static readonly MapCoord BottomShopCoord = new(3, 4);
    public static readonly MapCoord LeftEventCoord = new(1, 5);
    public static readonly MapCoord LeftEliteCoord = new(0, 6);
    public static readonly MapCoord LeftRestCoord = new(1, 7);
    public static readonly MapCoord BossCoord = new(3, 9);

    public static readonly MapCoord[] ClockwiseRingCoords =
    [
        StartCoord,
        RightRestCoord,
        RightEliteCoord,
        RightEventCoord,
        BottomShopCoord,
        LeftEventCoord,
        LeftEliteCoord,
        LeftRestCoord
    ];

    // Relative to MapMid visual center (960, 0 in TheMap local space -> 960, 540 on 1920x1080 screen).
    private static readonly Dictionary<MapCoord, Vector2> HeartOffsets = new()
    {
        [StartCoord] = new Vector2(0f, -185f),
        [BossCoord] = new Vector2(0f, -185f),
        [RightRestCoord] = new Vector2(195f, -275f),
        [RightEliteCoord] = new Vector2(335f, -95f),
        [RightEventCoord] = new Vector2(215f, 135f),
        [BottomShopCoord] = new Vector2(0f, 330f),
        [LeftEventCoord] = new Vector2(-215f, 135f),
        [LeftEliteCoord] = new Vector2(-335f, -95f),
        [LeftRestCoord] = new Vector2(-195f, -275f)
    };

    // Quadratic Bezier control point offsets for the 8 clockwise heart edges around MapMid center.
    public static readonly (MapCoord From, MapCoord To, Vector2 ControlOffset)[] HeartEdges =
    [
        (StartCoord, RightRestCoord, new Vector2(78f, -290f)),
        (RightRestCoord, RightEliteCoord, new Vector2(315f, -235f)),
        (RightEliteCoord, RightEventCoord, new Vector2(318f, 40f)),
        (RightEventCoord, BottomShopCoord, new Vector2(120f, 255f)),
        (BottomShopCoord, LeftEventCoord, new Vector2(-120f, 255f)),
        (LeftEventCoord, LeftEliteCoord, new Vector2(-318f, 40f)),
        (LeftEliteCoord, LeftRestCoord, new Vector2(-315f, -235f)),
        (LeftRestCoord, StartCoord, new Vector2(-78f, -290f))
    ];

    public override MapPoint StartingMapPoint { get; }
    public override MapPoint BossMapPoint { get; }
    protected override MapPoint?[,] Grid { get; } = new MapPoint?[7, GridRowCount];

    public MirrorSeaMap()
    {
        StartingMapPoint = CreatePoint(StartCoord, MapPointType.Ancient);
        BossMapPoint = CreatePoint(BossCoord, MapPointType.Boss);

        // Clockwise ring: 先古之民 -> 火堆 -> 精英怪 -> 事件房 -> 商店 -> 事件房 -> 精英怪 -> 火堆 -> Boss
        MapPoint r1 = PlaceRingPoint(RightRestCoord, MapPointType.RestSite);
        MapPoint r2 = PlaceRingPoint(RightEliteCoord, MapPointType.Elite);
        MapPoint r3 = PlaceRingPoint(RightEventCoord, MapPointType.Unknown);
        MapPoint b = PlaceRingPoint(BottomShopCoord, MapPointType.Shop);
        MapPoint l3 = PlaceRingPoint(LeftEventCoord, MapPointType.Unknown);
        MapPoint l2 = PlaceRingPoint(LeftEliteCoord, MapPointType.Elite);
        MapPoint l1 = PlaceRingPoint(LeftRestCoord, MapPointType.RestSite);

        // Start branches symmetrically left or right.
        StartingMapPoint.AddChildPoint(r1);
        StartingMapPoint.AddChildPoint(l1);

        // Bidirectional edges around the ring (backtracking is blocked dynamically in GetTravelablePoints).
        r1.AddChildPoint(r2);
        r2.AddChildPoint(r1);

        r2.AddChildPoint(r3);
        r3.AddChildPoint(r2);

        r3.AddChildPoint(b);
        b.AddChildPoint(r3);

        b.AddChildPoint(l3);
        l3.AddChildPoint(b);

        l3.AddChildPoint(l2);
        l2.AddChildPoint(l3);

        l2.AddChildPoint(l1);
        l1.AddChildPoint(l2);

        // Both final nodes (left rest if clockwise, right rest if counter-clockwise) return to the transformed 12:00 Boss.
        r1.AddChildPoint(BossMapPoint);
        l1.AddChildPoint(BossMapPoint);

        startMapPoints.Add(r1);
        startMapPoints.Add(l1);
    }

    private static IReadOnlyList<MapCoord> Visited(IRunState runState) =>
#if STS2_111
        (runState as RunState)?.VisitedMapCoords ?? [];
#else
        runState.VisitedMapCoords;
#endif

    public static bool IsBossPhase(IRunState runState) =>
        runState.Act is MirrorSea && Visited(runState).Count >= RingNodeCount + 1;

    public static Vector2 GetHeartPosition(MapCoord coord, Vector2 mapMidCenter) =>
        HeartOffsets.TryGetValue(coord, out Vector2 offset) ? mapMidCenter + offset : mapMidCenter;

    public static IEnumerable<MapPoint> GetTravelablePoints(IRunState runState, MapPoint currentPoint)
    {
        if (currentPoint.coord == BossCoord)
            return [];

        HashSet<MapCoord> visited = Visited(runState).ToHashSet();
        bool bossUnlocked = IsBossPhase(runState);

        List<MapPoint> next = [];
        foreach (MapPoint child in currentPoint.Children)
        {
            if (child.coord == BossCoord)
            {
                if (bossUnlocked && !visited.Contains(BossCoord))
                    next.Add(child);
                continue;
            }

            if (!visited.Contains(child.coord))
                next.Add(child);
        }

        return next;
    }

    private MapPoint PlaceRingPoint(MapCoord coord, MapPointType type)
    {
        MapPoint point = CreatePoint(coord, type);
        Grid[coord.col, coord.row] = point;
        return point;
    }

    private static MapPoint CreatePoint(MapCoord coord, MapPointType type) => new(coord.col, coord.row)
    {
        PointType = type,
        CanBeModified = false
    };
}
