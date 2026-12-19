using System.Numerics;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class SakuraBarragePattern
{
	public const int Width = 1920;
	public const int Height = 1080;
	public const float Step = 1f / 30f;
	public const float WorldToPixels = Height / 40f;
	public const float GroundProjection = 0.5f;
	public const float HeightProjection = 0.8660254f;
	public const float LaunchX = -20f * WorldToPixels;

	public readonly record struct Bounds(uint CreatureId, float Left, float Top, float Right, float Bottom);
	public readonly record struct Contact(float Time, int Projectile, uint CreatureId, Vector2 Position);
	public sealed record Plan(Bounds[] Targets, Projectile[] Projectiles, Contact[] Contacts);

	public sealed record Projectile(int Index, bool Large, float SpawnTime, float Radius, Vector2[] Path)
	{
		public float EndTime => SpawnTime + (Path.Length - 1) * Step;

		public Vector2 PositionAt(float time)
		{
			float index = Math.Clamp((time - SpawnTime) / Step, 0f, Path.Length - 1);
			int first = (int)index;
			return Vector2.Lerp(Path[first], Path[Math.Min(first + 1, Path.Length - 1)], index - first);
		}

		public Vector2 DirectionAt(float time)
		{
			int index = Math.Clamp((int)((time - SpawnTime) / Step), 0, Path.Length - 2);
			var delta = Path[index + 1] - Path[index];
			var direction = new Vector2(delta.X, -delta.Y / GroundProjection);
			return direction.LengthSquared() > 0f ? Vector2.Normalize(direction) : Vector2.UnitX;
		}
	}

	public static Projectile[] Create(float centerY)
	{
		var shots = new List<Projectile>(60);
		foreach (int side in new[] { -1, 1 })
			for (int wave = 0; wave < 2; wave++)
				for (int i = 0; i < 11; i++)
					shots.Add(CreateProjectile(shots.Count, false, wave * 0.32f + (i + 1) * 0.02f,
						new Vector2(LaunchX, centerY), side * (70f - i * 5f)));
		foreach (int side in new[] { -1, 1 })
			for (int wave = 0; wave < 2; wave++)
				for (int i = 0; i < 4; i++)
					shots.Add(CreateProjectile(shots.Count, true, 1.5f + wave * 0.2f,
						new Vector2(LaunchX + (10f - i * 3f) * WorldToPixels,
							centerY - side * i * 3f * WorldToPixels * GroundProjection), 0f));
		return shots.ToArray();
	}

	private static Projectile CreateProjectile(int index, bool large, float spawn, Vector2 origin, float angle)
	{
		float radians = angle * MathF.PI / 180f;
		var velocity = new Vector2(MathF.Cos(radians), MathF.Sin(radians)) * ((large ? 12f : 5.5f) * 0.2f);
		var position = Vector2.Zero;
		var path = new List<Vector2> { origin };
		for (int i = 1; i <= 600; i++)
		{
			float age = i * Step;
			float speed = velocity.Length();
			Vector2 direction = speed > 0f ? velocity / speed : Vector2.UnitX;
			bool accelerated = age + Step >= 1f;
			float forward = large ? 0.02f : accelerated ? 0.06f : -0.035f;
			float perpendicular = !large && accelerated ? -MathF.Sign(angle) * 0.02f : 0f;
			velocity += direction * forward + new Vector2(-direction.Y, direction.X) * perpendicular;
			position += velocity;
			Vector2 point = origin + new Vector2(position.X, -position.Y * GroundProjection) * WorldToPixels;
			path.Add(new Vector2(MathF.Round(point.X * 100f) / 100f, MathF.Round(point.Y * 100f) / 100f));
			if (point.X > Width - LaunchX || position.LengthSquared() > 150f * 150f)
				break;
		}
		return new Projectile(index, large, spawn, (large ? 1f : 0.85f) * WorldToPixels, path.ToArray());
	}

	public static Contact[] FindContacts(IReadOnlyList<Projectile> shots, IReadOnlyList<Bounds> targets)
	{
		var contacts = new List<Contact>();
		foreach (var shot in shots)
			foreach (var target in targets)
				for (int i = 1; i < shot.Path.Length; i++)
					if (Intersect(shot.Path[i - 1], shot.Path[i], target, shot.Radius, out float fraction))
					{
						contacts.Add(new Contact(shot.SpawnTime + (i - 1 + fraction) * Step, shot.Index,
							target.CreatureId, Vector2.Lerp(shot.Path[i - 1], shot.Path[i], fraction)));
						break;
					}
		return contacts.OrderBy(contact => contact.Time).ThenBy(contact => contact.Projectile)
			.ThenBy(contact => contact.CreatureId).ToArray();
	}

	internal static bool Intersect(Vector2 start, Vector2 end, Bounds box, float radius, out float entry)
	{
		entry = 0f;
		float exit = 1f;
		return Clip(start.X, end.X - start.X, box.Left - radius, box.Right + radius, ref entry, ref exit) &&
			Clip(start.Y, end.Y - start.Y, box.Top - radius, box.Bottom + radius, ref entry, ref exit);
	}

	private static bool Clip(float origin, float direction, float min, float max, ref float entry, ref float exit)
	{
		if (MathF.Abs(direction) < 0.000001f)
			return origin >= min && origin <= max;
		float a = (min - origin) / direction;
		float b = (max - origin) / direction;
		entry = Math.Max(entry, Math.Min(a, b));
		exit = Math.Min(exit, Math.Max(a, b));
		return entry <= exit;
	}

	public static List<int> Encode(IReadOnlyList<Bounds> targets)
	{
		List<int> result = [1, targets.Count];
		foreach (var box in targets)
		{
			int left = Quantize(box.Left, -Width * 200, Width * 300 - 1);
			int top = Quantize(box.Top, -Height * 200, Height * 300 - 1);
			result.AddRange([unchecked((int)box.CreatureId), left, top,
				Quantize(box.Right, left + 1, Width * 300), Quantize(box.Bottom, top + 1, Height * 300)]);
		}
		return result;
	}

	private static int Quantize(float value, int min, int max) =>
		float.IsNaN(value) ? max : (int)Math.Clamp(MathF.Round(value * 100f), min, max);

	public static Bounds[] Decode(IReadOnlyList<int> data, IReadOnlyCollection<uint> expectedIds)
	{
		if (data.Count < 2 || data[0] != 1 || data[1] != expectedIds.Count || data.Count != 2L + data[1] * 5L)
			throw new InvalidDataException("Invalid BIG SEVEN barrage bounds.");
		var boxes = new List<Bounds>(data[1]);
		var ids = new HashSet<uint>();
		for (int i = 2; i < data.Count; i += 5)
		{
			uint id = unchecked((uint)data[i]);
			var box = new Bounds(id, data[i + 1] / 100f, data[i + 2] / 100f, data[i + 3] / 100f, data[i + 4] / 100f);
			if (!expectedIds.Contains(id) || !ids.Add(id) || box.Left >= box.Right || box.Top >= box.Bottom ||
				box.Left < -Width * 2 || box.Right > Width * 3 || box.Top < -Height * 2 || box.Bottom > Height * 3)
				throw new InvalidDataException("Invalid BIG SEVEN barrage target.");
			boxes.Add(box);
		}
		return boxes.ToArray();
	}

	private static Projectile[] CreateFor(IReadOnlyList<Bounds> targets, IReadOnlySet<uint> minions)
	{
		var heights = targets.Where(box => !minions.Contains(box.CreatureId))
			.Select(box => (box.Top + box.Bottom) * 0.5f).Order().ToArray();
		return Create(heights.Length == 0 ? Height / 2f : Math.Clamp(heights[heights.Length / 2], 280f, 780f));
	}

	public static List<int> EncodePlan(IReadOnlyList<Bounds> targets, IReadOnlySet<uint> minions)
	{
		var data = Encode(targets);
		var boxes = Decode(data, targets.Select(box => box.CreatureId).ToArray());
		var contacts = FindContacts(CreateFor(boxes, minions), boxes);
		data[0] = 2;
		data.Add(contacts.Length);
		foreach (var contact in contacts)
			data.AddRange([contact.Projectile, unchecked((int)contact.CreatureId), (int)MathF.Round(contact.Time * 10000f),
				(int)MathF.Round(contact.Position.X * 100f), (int)MathF.Round(contact.Position.Y * 100f)]);
		return data;
	}

	public static Plan DecodePlan(IReadOnlyList<int> data, IReadOnlyCollection<uint> expectedIds, IReadOnlySet<uint> minions)
	{
		if (data.Count < 3 || data[0] != 2 || data[1] <= 0 || data[1] != expectedIds.Count || 2L + data[1] * 5L >= data.Count)
			throw new InvalidDataException("Invalid BIG SEVEN barrage plan.");
		int header = 2 + data[1] * 5;
		if (data.Count <= header || data[header] < 0 || data[header] > data[1] * 60 || data.Count != header + 1 + data[header] * 5)
			throw new InvalidDataException("Invalid BIG SEVEN barrage contacts.");
		var geometry = data.Take(header).ToArray();
		geometry[0] = 1;
		var boxes = Decode(geometry, expectedIds);
		var shots = CreateFor(boxes, minions);
		var contacts = new List<Contact>(data[header]);
		var pairs = new HashSet<(int, uint)>();
		for (int i = header + 1; i < data.Count; i += 5)
		{
			int projectile = data[i];
			uint creature = unchecked((uint)data[i + 1]);
			float time = data[i + 2] / 10000f;
			var point = new Vector2(data[i + 3] / 100f, data[i + 4] / 100f);
			if (projectile < 0 || projectile >= shots.Length || !expectedIds.Contains(creature) ||
				!pairs.Add((projectile, creature)) || time < shots[projectile].SpawnTime - 0.001f ||
				time > shots[projectile].EndTime + 0.001f || Math.Abs(point.X) > Width * 3 || Math.Abs(point.Y) > Height * 3)
				throw new InvalidDataException("Invalid BIG SEVEN barrage impact.");
			contacts.Add(new Contact(time, projectile, creature, point));
		}
		return new Plan(boxes, shots, contacts.OrderBy(contact => contact.Time).ThenBy(contact => contact.Projectile)
			.ThenBy(contact => contact.CreatureId).ToArray());
	}
}
