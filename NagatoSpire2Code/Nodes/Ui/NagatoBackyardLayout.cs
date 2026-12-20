using System.Text.Json.Serialization;
using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal sealed record BackyardFurniture(string Id, Rect2 Region, int Width, int Depth, float Size, int Initial = 0)
{
	public static readonly BackyardFurniture[] Catalog =
	[
		new("cushion", new(12, 112, 494, 321), 2, 2, 144, 1),
		new("lamp", new(620, 16, 296, 481), 2, 1, 108, 1),
		new("table", new(1008, 61, 520, 372), 3, 3, 239),
		new("bonsai", new(50, 517, 424, 498), 2, 1, 153),
		new("chest", new(534, 533, 466, 473), 3, 2, 222),
		new("screen", new(1023, 527, 512, 469), 4, 2, 320)
	];

	public AtlasTexture Texture(Texture2D atlas) => new() { Atlas = atlas, Region = Region, FilterClip = true };
}

internal sealed record BackyardPlacement(string Id, int X, int Y)
{
	[JsonIgnore] public BackyardFurniture Item => BackyardFurniture.Catalog.First(item => item.Id == Id);
	[JsonIgnore] public Rect2I Cells => new(X, Y, Item.Width, Item.Depth);
}

internal static class NagatoBackyardLayout
{
	public const int Columns = 24;
	public const int Rows = 10;
	private static readonly Vector2I[] Directions = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];
	private static readonly Vector2I[] Seats = [new(5, 4), new(17, 4), new(3, 0), new(19, 0)];
	private static readonly Rect2 Hearth = new(702, 699, 516, 96);

	public static Rect2 Floor(Rect2I cells) => new(cells.Position.X * 80, 650 + cells.Position.Y * 40,
		cells.Size.X * 80, cells.Size.Y * 40);

	public static Vector2 Feet(Vector2I cell) => Floor(new(cell, new(2, 1))).GetCenter();

	public static float Perspective(float y) => 0.82f + (y - 650) / 1500f;

	public static bool OnFloor(Rect2I cells)
	{
		if (cells.Position.X < 0 || cells.Position.Y < 0 || cells.End.X > Columns || cells.End.Y > Rows)
			return false;
		Rect2 area = Floor(cells);
		float inset = MathF.Max(0, 340 - (area.Position.Y - 650) * 3.4f);
		return area.Position.X >= inset && area.End.X <= 1920 - inset && !Hearth.Intersects(area);
	}

	public static bool Fits(BackyardPlacement placement, List<BackyardPlacement> furniture) =>
		placement.X is >= 0 and < Columns && placement.Y is >= 0 and < Rows &&
		OnFloor(placement.Cells) && !furniture.Any(other => other.Cells.Intersects(placement.Cells));

	public static bool HasExit(HashSet<Vector2I> free, Vector2I cell) =>
		Directions.Any(direction => free.Contains(cell + direction));

	public static HashSet<Vector2I> Walkable(List<BackyardPlacement> furniture)
	{
		var free = new HashSet<Vector2I>();
		for (int y = 0; y < Rows; y++)
		for (int x = 0; x < Columns - 1; x++)
		{
			var cells = new Rect2I(x, y, 2, 1);
			if (OnFloor(cells) && !furniture.Any(item => item.Cells.Intersects(cells)))
				free.Add(cells.Position);
		}
		return free;
	}

	public static List<Vector2I> RestPositions(HashSet<Vector2I> free)
	{
		List<Vector2I> result = [];
		foreach (Vector2I seat in Seats)
		{
			if (free.Count == 0)
				break;
			Vector2I next = free.MinBy(cell => Feet(cell).DistanceSquaredTo(Feet(seat)));
			result.Add(next);
			free.RemoveWhere(cell => Math.Abs(cell.X - next.X) < 4 && Math.Abs(cell.Y - next.Y) < 3);
		}
		return result;
	}

	public static Stack<Vector2I> Route(HashSet<Vector2I> free, Vector2I start)
	{
		var queue = new Queue<Vector2I>();
		var previous = new Dictionary<Vector2I, Vector2I> { [start] = start };
		queue.Enqueue(start);
		while (queue.TryDequeue(out var current))
		foreach (var direction in Directions)
		{
			var next = current + direction;
			if (free.Contains(next) && previous.TryAdd(next, current))
				queue.Enqueue(next);
		}
		var route = new Stack<Vector2I>();
		if (previous.Count > 1)
		{
			var target = previous.Keys.ElementAt(Random.Shared.Next(1, previous.Count));
			for (; target != start; target = previous[target])
				route.Push(target);
		}
		return route;
	}
}
