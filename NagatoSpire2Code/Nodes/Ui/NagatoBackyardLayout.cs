namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Cosmetic randomness only; never consumes a run or multiplayer RNG.</summary>
public static class NagatoBackyardLayout
{
	public const int GuestCount = 4;

	public static T[] Shuffle<T>(IEnumerable<T> source, Random random)
	{
		T[] items = source.ToArray();
		for (int i = items.Length - 1; i > 0; i--)
		{
			int other = random.Next(i + 1);
			(items[i], items[other]) = (items[other], items[i]);
		}
		return items;
	}

	public static BackyardSeat[] CreateSeats(Random random)
	{
		// One guest per separated floor zone: do not randomize into the hearth,
		// doorway, return button or another guest's silhouette.
		BackyardSeat[] zones =
		[
			new(330f, 775f, 230f), new(1590f, 775f, 230f),
			new(750f, 975f, 280f), new(1170f, 975f, 280f)
		];
		return Shuffle(zones.Select(seat => seat with
		{
			X = seat.X + random.NextSingle() * 70f - 35f,
			Y = seat.Y + random.NextSingle() * 24f - 12f
		}), random);
	}
}

public readonly record struct BackyardSeat(float X, float Y, float Height);
