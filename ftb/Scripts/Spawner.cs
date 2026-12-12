using Godot;

/// <summary>Produces boxes and pushes them into the building it faces. Artwork is the "Sprite" child in Spawner.tscn.</summary>
public partial class Spawner : Node2D
{
	[Export] float Interval = 0.2f;
	[Export] public PackedScene ItemScene;

	static readonly Color[] Palette =
	{
		new Color("e4572e"), new Color("f3a712"), new Color("29bf12"), new Color("2e86ab"), new Color("a24bcd"),
	};

	public Dir Facing { get; private set; }
	public Vector2I Cell { get; private set; }

	Factory _world;
	Sprite2D _sprite;
	float _timer;
	int _count;

	public void Init(Factory world, Vector2I cell, Dir facing)
	{
		_world = world;
		Cell = cell;
		Facing = facing;
		Position = Factory.CellCenter(cell);
		_sprite = GetNode<Sprite2D>("Sprite");
		UpdateSprite();
	}

	public void SetFacing(Dir facing)
	{
		Facing = facing;
		UpdateSprite();
		_world.RefreshAround(Cell);
	}

	// the sprite's drawn triangle points Left by default, so rotate relative to Left (180°)
	void UpdateSprite() => _sprite.RotationDegrees = Facing.Degrees() - 180f;

	public override void _Process(double delta)
	{
		if (_world == null) return; // not placed by the Factory yet

		_timer += (float)delta;
		if (_timer < Interval) return;

		if (_world.Get(Cell + Facing.ToVec()) is not IBuilding next || !next.CanAccept(Facing))
			return; // wait until the output is free

		_timer = 0f;
		var item = ItemScene.Instantiate<Item>();
		item.Color = Palette[_count++ % Palette.Length];
		_world.ItemLayer.AddChild(item);
		item.GlobalPosition = Position;
		next.Accept(item, Facing);
	}
}
