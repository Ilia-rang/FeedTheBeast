using Godot;

/// <summary>A box travelling through the factory. Position is driven by whatever currently holds it.</summary>
public partial class Item : Node2D
{
	/// <summary>0 = entry edge of the current belt, 0.5 = centre, 1 = exit edge.</summary>
	public float Progress;
	/// <summary>Direction the item was moving when it entered the current belt.</summary>
	public Dir EntryDir;

	Color _color = Colors.Orange;

	/// <summary>Fill colour; the "Border" child uses a darker shade of it.</summary>
	public Color Color
	{
		get => _color;
		set
		{
			_color = value;
			if (IsNodeReady()) ApplyColor();
		}
	}

	public override void _Ready() => ApplyColor();

	void ApplyColor()
	{
		GetNode<Polygon2D>("Border").Color = _color.Darkened(0.55f);
		GetNode<Polygon2D>("Fill").Color = _color;
	}
}
