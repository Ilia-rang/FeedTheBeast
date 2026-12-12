using Godot;

/// <summary>Cardinal directions, ordered clockwise (screen space, Y down).</summary>
public enum Dir { Right, Down, Left, Up }

public static class DirExt
{
	public static Vector2I ToVec(this Dir d) => d switch
	{
		Dir.Right => Vector2I.Right,
		Dir.Down => Vector2I.Down,
		Dir.Left => Vector2I.Left,
		_ => Vector2I.Up,
	};

	public static Dir Cw(this Dir d) => (Dir)(((int)d + 1) % 4);
	public static Dir Ccw(this Dir d) => (Dir)(((int)d + 3) % 4);
	public static Dir Opposite(this Dir d) => (Dir)(((int)d + 2) % 4);

	/// <summary>Angle in degrees where Right = 0, Down = 90, Left = 180, Up = 270.</summary>
	public static float Degrees(this Dir d) => (int)d * 90f;

	public static string Arrow(this Dir d) => d switch
	{
		Dir.Right => "→",
		Dir.Down => "↓",
		Dir.Left => "←",
		_ => "↑",
	};

	public static bool TryFromDelta(Vector2I delta, out Dir dir)
	{
		dir = Dir.Right;
		if (delta == Vector2I.Right) dir = Dir.Right;
		else if (delta == Vector2I.Down) dir = Dir.Down;
		else if (delta == Vector2I.Left) dir = Dir.Left;
		else if (delta == Vector2I.Up) dir = Dir.Up;
		else return false;
		return true;
	}
}

/// <summary>Anything that can take an item from a belt or spawner.</summary>
public interface IBuilding
{
	/// <param name="moving">Direction the incoming item is travelling.</param>
	bool CanAccept(Dir moving);
	void Accept(Item item, Dir moving);
}
