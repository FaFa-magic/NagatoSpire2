using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Copies artwork only, never running another mod's rest-site scripts.</summary>
public partial class NNagatoBackyardGuest : Node2D
{
	private static readonly string[] RestAnimations =
		["sit_loop", "sit", "rest_loop", "rest", "sleep", "glory_loop", "hive_loop", "overgrowth_loop", "idle", "normal"];
	private readonly List<Node2D> _spines = [];
	private readonly HashSet<ulong> _initialized = [];
	private Node2D _art = null!;
	private Node2D _placement = null!;
	private BackyardSeat _seat;
	private float _age;
	private float _settledFor;
	private int _settledFrames;
	private float _anchorRefresh;
	private bool _fitted;
	public ModelId CharacterId { get; private set; } = null!;
	public BackyardSeat Seat => _seat;
	public Action<NNagatoBackyardGuest>? LoadFailed { get; set; }

	public static NNagatoBackyardGuest? Create(CharacterModel character, PackedScene scene, BackyardSeat seat)
	{
		Node original = scene.Instantiate();
		Node2D? artwork = null;
		try
		{
			// Duplicate without the Scripts, Signals or UseInstantiation flags.
			// In particular, NRestSiteCharacter._Ready must never touch a missing RunState.
			artwork = original.Duplicate(0) as Node2D;
		}
		finally
		{
			original.Free();
		}
		if (artwork == null)
			return null;
		var guest = new NNagatoBackyardGuest
		{
			Name = "Guest_" + character.Id.Entry,
			CharacterId = character.Id,
			_seat = seat,
			_art = artwork,
			Position = new Vector2(seat.X, seat.Y),
			ZIndex = (int)seat.Y,
			Visible = false
		};
		guest.SanitizeArtwork(artwork);
		if (guest._spines.Count == 0)
		{
			artwork.Free();
			guest.Free();
			return null;
		}
		guest._placement = new Node2D { Name = "FittedArtwork" };
		guest.AddChild(guest._placement);
		guest._placement.AddChild(artwork);
		return guest;
	}

	private void SanitizeArtwork(Node node)
	{
		if (node is Control control)
		{
			// Selection reticles and thought bubbles belong to gameplay, not this room.
			control.Visible = false;
			control.MouseFilter = Control.MouseFilterEnum.Ignore;
			control.FocusMode = Control.FocusModeEnum.None;
		}
		if (node is Node2D spine && spine.GetClass() == MegaSprite.spineClassName)
			_spines.Add(spine);
		if (node is AudioStreamPlayer audio)
			audio.Autoplay = false;
		if (node is AudioStreamPlayer2D audio2D)
			audio2D.Autoplay = false;
		foreach (Node child in node.GetChildren())
			SanitizeArtwork(child);
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;
		if (_fitted)
		{
			_anchorRefresh += (float)delta;
			if (_anchorRefresh >= 0.12f)
			{
				_anchorRefresh = 0f;
				FitToSeat();
			}
			return;
		}
		foreach (Node2D node in _spines)
		{
			if (_initialized.Contains(node.GetInstanceId()))
				continue;
			var sprite = new MegaSprite(node);
			if (!sprite.IsAnimationStateReady())
				continue;
			string? animation = RestAnimations.FirstOrDefault(sprite.HasAnimation);
			if (animation != null)
			{
				MegaAnimationState state = sprite.GetAnimationState();
				state.SetAnimation(animation);
				using MegaTrackEntry? track = state.GetCurrent(0);
				if (track != null)
				{
					track.SetMixDuration(0f);
					track.SetTrackTime(track.GetAnimationEnd() * Random.Shared.NextSingle());
				}
				state.Update(0f);
				if (sprite.GetSkeleton() is { } skeleton)
					state.Apply(skeleton);
			}
			_initialized.Add(node.GetInstanceId());
		}
		// The first animation Apply can still expose setup-pose bounds until Spine
		// updates its world transforms. Fit only after several rendered-pose updates.
		if (!_fitted && _initialized.Count == _spines.Count)
		{
			_settledFor += (float)delta;
			_settledFrames++;
			if (_settledFor >= 0.18f && _settledFrames >= 3)
				FitToSeat();
		}
		if (!_fitted && _age > 4f)
			LoadFailed?.Invoke(this);
		if (_age > 4f && !_fitted)
			SetProcess(false);
	}

	private void FitToSeat()
	{
		Rect2? combined = null;
		// Measure in the original artwork coordinates, excluding the previous fit.
		Transform2D inverse = _placement.GlobalTransform.AffineInverse();
		foreach (Node2D node in _spines)
		{
			Rect2 bounds = new MegaSprite(node).GetSkeleton()!.GetBounds();
			if (bounds.Size.X <= 0f || bounds.Size.Y <= 0f)
				continue;
			Transform2D transform = inverse * node.GlobalTransform;
			Rect2 projected = transform * bounds;
			combined = combined is { } previous ? previous.Merge(projected) : projected;
		}
		if (combined is not { } fullBounds || fullBounds.Size.Y < 1f)
			return;
		// Keep size fixed after the first fit; only correct the floor anchor as the
		// rest animation moves. No scale breathing, texture regeneration or viewport.
		float scale = _fitted ? _placement.Scale.X : MathF.Min(_seat.Height / fullBounds.Size.Y, 335f / fullBounds.Size.X);
		Vector2 centerBottom = new(fullBounds.GetCenter().X, fullBounds.End.Y);
		_placement.Scale = Vector2.One * scale;
		_placement.Position = -centerBottom * scale;
		if (!_fitted)
			AddShadow(MathF.Min(fullBounds.Size.X * scale * 0.40f, 120f));
		Visible = true;
		_fitted = true;
	}

	private void AddShadow(float radius)
	{
		var shadow = new Polygon2D { Name = "FloorShadow", Color = new Color(0.12f, 0.06f, 0.08f, 0.16f), ZIndex = -1 };
		shadow.Polygon = Enumerable.Range(0, 32).Select(index =>
		{
			float angle = index * Mathf.Tau / 32f;
			return new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * 15f + 2f);
		}).ToArray();
		AddChild(shadow);
	}

	public override void _ExitTree() => LoadFailed = null;
}
