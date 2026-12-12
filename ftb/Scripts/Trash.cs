using Godot;

/// <summary>Accepts anything from any side and destroys it. Artwork is the "Sprite" child in Trash.tscn.</summary>
public partial class Trash : Node2D, IBuilding
{
	public Vector2I Cell { get; private set; }
	public int Consumed { get; private set; }

	public void Init(Vector2I cell)
	{
		Cell = cell;
		Position = Factory.CellCenter(cell);
	}

	public bool CanAccept(Dir moving) => true;

	public void Accept(Item item, Dir moving)
	{
		Consumed++;
		item.QueueFree();
	}
}
