using Godot;
using System.Collections.Generic;

/// <summary>
/// One conveyor tile. Holds several items, moves them from the entry edge through the
/// centre to the exit edge, and hands the front item to the building it faces.
/// </summary>
public partial class Belt : Node2D, IBuilding
{
	[Export] public float Speed = 1.6f;      // tiles per second
	public const float Spacing = 0.32f;   // minimum progress gap between two items

	static readonly Texture2D StraightTex = GD.Load<Texture2D>("res://TileMap/conveyers/conveyerStraight.png");
	static readonly Texture2D CwTex = GD.Load<Texture2D>("res://TileMap/conveyers/conveyerRight.png");   // clockwise turn
	static readonly Texture2D CcwTex = GD.Load<Texture2D>("res://TileMap/conveyers/conveyerLeft.png");   // counter-clockwise turn

	public Dir Facing { get; private set; }
	public Vector2I Cell { get; private set; }

	Factory _world;
	Sprite2D _sprite;
	readonly List<Item> _items = new(); // index 0 = front-most

	public void Init(Factory world, Vector2I cell, Dir facing)
	{
		_world = world;
		Cell = cell;
		Facing = facing;
		Position = Factory.CellCenter(cell);
		_sprite = GetNode<Sprite2D>("Sprite");
		Refresh();
	}

	public void SetFacing(Dir facing)
	{
		if (Facing == facing) return;
		Facing = facing;
		_world.RefreshAround(Cell);
	}

	/// <summary>Picks straight / turn artwork depending on which neighbour feeds this belt.</summary>
	public void Refresh()
	{
		Vector2I fv = Facing.ToVec();

		if (Feeds(Cell - fv, Facing))
		{
			Show(StraightTex, Facing.Degrees());
			return;
		}

		foreach (Dir side in new[] { Facing.Cw(), Facing.Ccw() })
		{
			Dir feederMoves = side.Opposite();
			if (!Feeds(Cell + side.ToVec(), feederMoves)) continue;

			Vector2I f = feederMoves.ToVec();
			int cross = f.X * fv.Y - f.Y * fv.X; // > 0 : clockwise on screen
			if (cross > 0) Show(CwTex, Facing.Degrees());
			else Show(CcwTex, Facing.Degrees() - 180f);
			return;
		}

		Show(StraightTex, Facing.Degrees());
	}

	void Show(Texture2D tex, float degrees)
	{
		_sprite.Texture = tex;
		_sprite.RotationDegrees = degrees;
	}

	/// <summary>True if the building at <paramref name="cell"/> pushes items in direction <paramref name="dir"/>.</summary>
	bool Feeds(Vector2I cell, Dir dir) => _world.Get(cell) switch
	{
		Belt b => b.Facing == dir,
		Spawner s => s.Facing == dir,
		_ => false,
	};

	// ---- IBuilding -------------------------------------------------------

	public bool CanAccept(Dir moving)
	{
		if (moving == Facing.Opposite()) return false; // head-on: we face the sender
		return _items.Count == 0 || _items[^1].Progress >= Spacing;
	}

	public void Accept(Item item, Dir moving)
	{
		item.Progress = 0f;
		item.EntryDir = moving;
		_items.Add(item);
		Place(item);
	}

	// ---- simulation ------------------------------------------------------

	public override void _Process(double delta)
	{
		float step = Speed * (float)delta;

		for (int i = 0; i < _items.Count; i++)
		{
			Item item = _items[i];
			float limit = i == 0 ? 1f : _items[i - 1].Progress - Spacing;
			item.Progress = Mathf.Min(item.Progress + step, limit);

			if (i == 0 && item.Progress >= 1f)
			{
				if (_world.Get(Cell + Facing.ToVec()) is IBuilding next && next.CanAccept(Facing))
				{
					_items.RemoveAt(0);
					next.Accept(item, Facing);
					i--; // list shifted
					continue;
				}
			}

			Place(item);
		}
	}

	void Place(Item item)
	{
		Vector2 center = Position;
		float half = Factory.Tile / 2f;
		Vector2 entry = center - (Vector2)item.EntryDir.ToVec() * half;
		Vector2 exit = center + (Vector2)Facing.ToVec() * half;

		item.GlobalPosition = item.Progress < 0.5f
			? entry.Lerp(center, item.Progress * 2f)
			: center.Lerp(exit, (item.Progress - 0.5f) * 2f);
	}

	public void ClearItems()
	{
		foreach (Item item in _items) item.QueueFree();
		_items.Clear();
	}
}
