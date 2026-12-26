using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Helpers;
using NagatoSpire2.NagatoSpire2Code.Characters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal partial class NNagatoBackyardActor : Node2D
{
	private const float WalkSpeed = 0.85f;
	private Node2D _visual = null!;
	private MegaSprite _sprite = null!;
	private MegaAnimationState? _animation;
	private HashSet<Vector2I> _free = [];
	private Stack<Vector2I> _route = [];
	private Vector2I _cell = new(6, 5);
	private float _wait = 1.5f;
	private float _size;
	private int _fitFrames;
	private int _facing = 1;
	private bool _editing;

	public NagatoSkin Skin { get; init; }
	public Rect2I Feet => new(_cell, new(2, 1));

	public override void _Ready()
	{
		_visual = ClassDB.Instantiate(MegaSprite.spineClassName).As<Node2D>();
		_visual.Name = "SpineSprite";
		_visual.Visible = false;
		_sprite = new MegaSprite(_visual);
		var skeleton = ResourceLoader.Load<Resource>(NagatoSkinManager.GetDefinition(Skin).SpineSkeletonDataPath);
		_sprite.SetSkeletonDataRes(new MegaSkeletonDataResource(skeleton));
		AddChild(_visual);
		this.RunWhenSpineReady(_sprite, state =>
		{
			_animation = state;
			Play("stand");
		});
	}

	public void SetFloor(HashSet<Vector2I> free, bool editing)
	{
		_free = free;
		_editing = editing;
		_route.Clear();
		if (!_free.Contains(_cell) || !NagatoBackyardLayout.HasExit(free, _cell))
			_cell = free.Where(p => NagatoBackyardLayout.HasExit(free, p)).DefaultIfEmpty(free.First())
				.MinBy(p => p.DistanceSquaredTo(_cell));
		Position = NagatoBackyardLayout.Feet(_cell);
		Scale = Vector2.One * NagatoBackyardLayout.Perspective(Position.Y);
		if (_animation != null)
		{
			Play("stand");
			_wait = 1f;
		}
	}

	private void Play(string name)
	{
		_animation!.SetAnimation(name);
		_animation.SetTimeScale(name == "walk" ? WalkSpeed : 1f);
		_fitFrames = 4;
	}

	public override void _Process(double delta)
	{
		if (_animation == null)
			return;
		if (_fitFrames > 0 && --_fitFrames == 0)
		{
			var bounds = _sprite.GetSkeleton()!.GetBounds();
			if (!bounds.HasArea())
			{
				_fitFrames = 1;
				return;
			}
			if (_size == 0)
				_size = MathF.Min(270 / bounds.Size.Y, 245 / bounds.Size.X);
			_visual.Scale = new(_size * _facing, _size);
			_visual.Position = -new Vector2(bounds.GetCenter().X, bounds.End.Y) * _visual.Scale;
			_visual.Visible = true;
		}
		if (_editing || !_visual.Visible || _free.Count == 0 || (_wait -= (float)delta) > 0)
			return;
		if (_route.Count == 0)
		{
			_route = NagatoBackyardLayout.Route(_free, _cell);
			if (Position != NagatoBackyardLayout.Feet(_cell))
				_route.Push(_cell);
			if (_route.Count == 0)
			{
				_wait = 3;
				return;
			}
			Play("walk");
		}
		var next = _route.Peek();
		if (next.X != _cell.X && Math.Sign(next.X - _cell.X) != _facing)
		{
			_facing *= -1;
			_visual.Scale *= new Vector2(-1, 1);
			_visual.Position *= new Vector2(-1, 1);
		}
		Vector2 target = NagatoBackyardLayout.Feet(next);
		Position = Position.MoveToward(target, (float)delta * WalkSpeed * (next.X == _cell.X ? 62 : 124));
		Scale = Vector2.One * NagatoBackyardLayout.Perspective(Position.Y);
		if (Position != target)
			return;
		_cell = _route.Pop();
		if (_route.Count > 0)
			return;
		Play("stand");
		_wait = Random.Shared.Next(2, 6);
	}

	public override void _Draw()
	{
		DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.19f));
		DrawCircle(Vector2.Zero, 82, new Color(0.16f, 0.06f, 0.06f, 0.22f), antialiased: true);
	}
}
