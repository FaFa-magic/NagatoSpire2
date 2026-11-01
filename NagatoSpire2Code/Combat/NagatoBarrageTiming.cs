namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoBarrageTiming
{
	private static readonly AsyncLocal<int> Depth = new();
	public static bool SkipDamageWait(float fastSeconds, float standardSeconds, bool ignoreCombatEnd) =>
		Depth.Value > 0 && !ignoreCombatEnd && fastSeconds == 0.1f && standardSeconds == 0.2f;

	public static IDisposable Enter() => new Scope();

	private sealed class Scope : IDisposable
	{
		private readonly int _previous = Depth.Value;
		private bool _disposed;
		public Scope() => Depth.Value = _previous + 1;
		public void Dispose()
		{
			if (_disposed)
				return;
			_disposed = true;
			Depth.Value = _previous;
		}
	}
}
