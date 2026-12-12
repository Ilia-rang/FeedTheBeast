using Godot;
using System.Collections.Generic;

/// <summary>
/// The grid world: owns every building, draws the ground and handles building placement.
/// Controls: 1 belt, 2 spawner, 3 trash | R rotate (Shift+R reverse) | LMB place / drag belts | RMB remove.
/// </summary>
public partial class Factory : Node2D
{
	public const int Tile = 64;   // must match the texture size (64x64 px)
	public const int Width = 96;
	public const int Height = 64; //waw

	enum Tool { Belt, Spawner, Trash }

	[Export] public PackedScene BeltScene;
	[Export] public PackedScene SpawnerScene;
	[Export] public PackedScene TrashScene;

	public Node2D ItemLayer { get; private set; }

	readonly Dictionary<Vector2I, Node2D> _cells = new();
	Texture2D _grass;
	Texture2D _belt, _spawner, _trash;
	Sprite2D _ghost;
	Label _hud;

	Tool _tool = Tool.Belt;
	Dir _facing = Dir.Right;
	Vector2I? _lastPaint;

	public static Vector2 CellCenter(Vector2I c) => new((c.X + 0.5f) * Tile, (c.Y + 0.5f) * Tile);
	public static bool InBounds(Vector2I c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

	public Node2D Get(Vector2I c) => _cells.TryGetValue(c, out var n) ? n : null;

	public override void _Ready()
	{
		_grass = GD.Load<Texture2D>("res://TileMap/grassTemp2.png");
		_belt = GD.Load<Texture2D>("res://TileMap/conveyers/conveyerStraight.png");
		_spawner = GD.Load<Texture2D>("res://TileMap/spawner.png");
		_trash = GD.Load<Texture2D>("res://TileMap/trash.png");

		ItemLayer = GetNode<Node2D>("ItemLayer");
		_ghost = GetNode<Sprite2D>("Ghost");
		_hud = GetNode<Label>("HUD/Label");

		if (GetNodeOrNull<Camera2D>("Player") is Camera2D cam)
			cam.Position = new Vector2(Width * Tile / 2f, Height * Tile / 2f);

		RegisterSceneBuildings();
		UpdateHud();
	}

	/// <summary>
	/// Adopts the buildings placed by hand in the scene tree (children of Main).
	/// Position picks the cell; the node's rotation in the editor picks the facing.
	/// </summary>
	void RegisterSceneBuildings()
	{
		// recursive, so buildings can be grouped under folder nodes (e.g. "DemoBelts")
		foreach (Node child in FindChildren("*", "", true, false))
		{
			if (child is not (Belt or Spawner or Trash)) continue;
			var node = (Node2D)child;

			Vector2 pos = ToLocal(node.GlobalPosition); // position in Main's space, whatever the parent
			var cell = new Vector2I(Mathf.FloorToInt(pos.X / Tile), Mathf.FloorToInt(pos.Y / Tile));
			var facing = (Dir)Mathf.PosMod(Mathf.RoundToInt(node.GlobalRotationDegrees / 90f), 4);
			node.GlobalRotation = 0; // from here on the building rotates its own sprite

			if (!InBounds(cell) || Get(cell) != null)
			{
				GD.PushWarning($"{node.Name}: cell {cell} is outside the map or already taken, removing it.");
				node.QueueFree();
				continue;
			}
			Register(node, cell, facing);
		}
	}


	// absoluteno nenujen metod
	// za sega
	public override void _Draw()
	{
		for (int y = 0; y < Height; y++)
			for (int x = 0; x < Width; x++)
				DrawTexture(_grass, new Vector2(x * Tile, y * Tile));
	}

	// ---- placement -------------------------------------------------------

	void Place(Vector2I cell, Tool tool, Dir facing)
	{
		if (!InBounds(cell)) return;

		// re-placing the same kind just rotates it
		Node2D existing = Get(cell);
		if (existing is Belt b && tool == Tool.Belt) { b.SetFacing(facing); return; }
		if (existing is Spawner s && tool == Tool.Spawner) { s.SetFacing(facing); return; }
		if (existing is Trash && tool == Tool.Trash) return;
		if (existing != null) Remove(cell);

		PackedScene scene = tool switch { Tool.Belt => BeltScene, Tool.Spawner => SpawnerScene, _ => TrashScene };
		var node = scene.Instantiate<Node2D>();
		AddChild(node);
		Register(node, cell, facing);
	}

	/// <summary>Puts a building that is already in the tree onto the grid. Used by both the scene and the player.</summary>
	void Register(Node2D node, Vector2I cell, Dir facing)
	{
		switch (node)
		{
			case Belt belt: belt.Init(this, cell, facing); break;
			case Spawner sp: sp.Init(this, cell, facing); break;
			case Trash tr: tr.Init(cell); break;
		}
		_cells[cell] = node;
		RefreshAround(cell);
	}

	void Remove(Vector2I cell)
	{
		Node2D node = Get(cell);
		if (node == null) return;
		if (node is Belt belt) belt.ClearItems();
		node.QueueFree();
		_cells.Remove(cell);
		RefreshAround(cell);
	}

	/// <summary>Re-evaluates belt artwork for the cell and its four neighbours.</summary>
	public void RefreshAround(Vector2I cell)
	{
		(Get(cell) as Belt)?.Refresh();
		foreach (Dir d in new[] { Dir.Right, Dir.Down, Dir.Left, Dir.Up })
			(Get(cell + d.ToVec()) as Belt)?.Refresh();
	}

	// ---- input -----------------------------------------------------------

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is not InputEventKey { Pressed: true, Echo: false } k) return;

		switch (k.Keycode)
		{
			case Key.Key1: _tool = Tool.Belt; break;
			case Key.Key2: _tool = Tool.Spawner; break;
			case Key.Key3: _tool = Tool.Trash; break;
			case Key.R: _facing = k.ShiftPressed ? _facing.Ccw() : _facing.Cw(); break;
			default: return;
		}
		UpdateHud();
		
	}

	public override void _Process(double delta)
	{
		Vector2 mouse = GetGlobalMousePosition();
		var cell = new Vector2I(Mathf.FloorToInt(mouse.X / Tile), Mathf.FloorToInt(mouse.Y / Tile));
		bool inside = InBounds(cell);

		UpdateGhost(cell, inside);

		if (inside && Input.IsMouseButtonPressed(MouseButton.Right))
		{
			Remove(cell);
			_lastPaint = null;
		}
		else if (inside && Input.IsMouseButtonPressed(MouseButton.Left))
		{
			Paint(cell);
		}
		else if (!Input.IsMouseButtonPressed(MouseButton.Left))
		{
			_lastPaint = null;
		}
	}

	void Paint(Vector2I cell)
	{
		if (_lastPaint == cell) return;

		// dragging a belt line: aim the previous belt (and the new one) along the drag
		if (_tool == Tool.Belt && _lastPaint is Vector2I last &&
			DirExt.TryFromDelta(cell - last, out Dir drag))
		{
			if (Get(last) is Belt prev) prev.SetFacing(drag);
			_facing = drag;
			UpdateHud();
		}

		Place(cell, _tool, _facing);
		_lastPaint = cell;
	}

	void UpdateGhost(Vector2I cell, bool inside)
	{
		_ghost.Visible = inside;
		if (!inside) return;

		_ghost.Position = CellCenter(cell);
		switch (_tool)
		{
			case Tool.Belt:
				_ghost.Texture = _belt;
				_ghost.RotationDegrees = _facing.Degrees();
				break;
			case Tool.Spawner:
				_ghost.Texture = _spawner;
				_ghost.RotationDegrees = _facing.Degrees() - 180f; // sprite points Left by default
				break;
			default:
				_ghost.Texture = _trash;
				_ghost.RotationDegrees = 0;
				break;
		}
	}

	void UpdateHud()
	{
		string tool = _tool switch { Tool.Belt => "Belt", Tool.Spawner => "Spawner", _ => "Trash" };
		_hud.Text = $"Tool: {tool}  Direction: {_facing.Arrow()}\n" +
					"[1] Belt  [2] Spawner  [3] Trash   [R] Rotate (Shift+R reverse)\n" +
					"LMB place / drag belts   RMB remove   WASD move   Wheel zoom";
	}
}
