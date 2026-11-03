using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>A local display-only lounge. No Player, RunState or rest-site room is created.</summary>
[GlobalClass]
public partial class NNagatoBackyardScreen : Control
{
	private readonly List<NNagatoBackyardGuest> _guests = [];
	private CharacterModel[] _candidates = [];
	private int _nextCandidate;
	private Node2D _stage = null!;
	private NBackButton _backButton = null!;
	private Tween? _fade;
	private bool _closing;
	public Action? CloseRequested { get; set; }
	public bool IsMultiplayer { get; set; }
	public IReadOnlyList<NNagatoBackyardGuest> Guests => _guests;

	public override void _Ready()
	{
		_stage = GetNode<Node2D>("Stage");
		_backButton = GetNode<NBackButton>("BackButton");
		_backButton.Connect(NClickableControl.SignalName.Released,
			Callable.From<NButton>(_ => RequestClose()));
		// Use the game's own modal hotkey blocker, then put this room's Back on top.
		NHotkeyManager.Instance?.AddBlockingScreen(this);
		GetNode<Label>("Status").Text = new LocString("main_menu_ui",
			IsMultiplayer ? "NAGATO_BACKYARD.multiplayer_status" : "NAGATO_BACKYARD.status").GetFormattedText();
		Resized += RefreshLayout;
		RefreshLayout();
		PopulateGuests();
		Modulate = new Color(1f, 1f, 1f, 0f);
		_fade = CreateTween();
		_fade.TweenProperty(this, "modulate:a", 1f, 0.24f);
		_backButton.Enable();
		_backButton.FocusMode = FocusModeEnum.All;
		_backButton.GrabFocus();
	}

	private void RefreshLayout()
	{
		float scale = MathF.Min(Size.X / 1920f, Size.Y / 1080f);
		_stage.Scale = Vector2.One * scale;
		_stage.Position = (Size - new Vector2(1920f, 1080f) * scale) * 0.5f;
	}

	private void PopulateGuests()
	{
		BackyardSeat[] seats = NagatoBackyardLayout.CreateSeats(Random.Shared);
		IEnumerable<CharacterModel> models = ModelDb.AllCharacters
			.Where(character => character.IsPlayable)
			.DistinctBy(character => character.Id);
		_candidates = NagatoBackyardLayout.Shuffle(models, Random.Shared);
		foreach (BackyardSeat seat in seats)
			SpawnGuest(seat);
	}

	private void SpawnGuest(BackyardSeat seat)
	{
		while (_nextCandidate < _candidates.Length)
		{
			CharacterModel model = _candidates[_nextCandidate++];
			try
			{
				string path = model.RestSiteAnimPath;
				if (string.IsNullOrWhiteSpace(path) || !ResourceLoader.Exists(path))
					continue;
				PackedScene? scene = ResourceLoader.Load<PackedScene>(path);
				if (scene == null)
					continue;
				NNagatoBackyardGuest? guest = NNagatoBackyardGuest.Create(model, scene, seat);
				if (guest == null)
					continue;
				_stage.AddChild(guest);
				_guests.Add(guest);
				guest.LoadFailed = OnGuestLoadFailed;
				return;
			}
			catch (Exception exception)
			{
				GD.PushWarning($"[NagatoBackyard] Skipping {model.Id}: {exception.Message}");
			}
		}
		GD.PushWarning($"[NagatoBackyard] Only {_guests.Count} usable loaded rest-site characters were available.");
	}

	private void OnGuestLoadFailed(NNagatoBackyardGuest guest)
	{
		GD.PushWarning($"[NagatoBackyard] Replacing unavailable rest-site artwork for {guest.CharacterId}.");
		_guests.Remove(guest);
		guest.LoadFailed = null;
		guest.QueueFree();
		SpawnGuest(guest.Seat);
	}

	public void RequestClose()
	{
		if (_closing)
			return;
		_closing = true;
		_backButton.Disable();
		_fade?.Kill();
		_fade = CreateTween();
		_fade.TweenProperty(this, "modulate:a", 0f, 0.16f);
		_fade.TweenCallback(Callable.From(() => CloseRequested?.Invoke()));
	}

	public void Deactivate()
	{
		_closing = true;
		_fade?.Kill();
		if (GodotObject.IsInstanceValid(_backButton))
			_backButton.Disable();
		NHotkeyManager.Instance?.RemoveBlockingScreen(this);
	}

	public override void _ExitTree()
	{
		_fade?.Kill();
		NHotkeyManager.Instance?.RemoveBlockingScreen(this);
		CloseRequested = null;
		Resized -= RefreshLayout;
	}
}
