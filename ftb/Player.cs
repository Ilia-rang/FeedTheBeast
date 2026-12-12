using Godot;
using System;
using System.Runtime.InteropServices.JavaScript;

public partial class Player : Camera2D
{
	[Export] public float MaxSpeed = 600.0f;
	[Export] public float Acceleration = 7.0f;

	[Export] public float ZoomStep = 1.1f;
	[Export] public Vector2 ZoomMax = new Vector2(3f, 3f);
	[Export] public Vector2 ZoomMin = new Vector2(0.3f, 0.3f);
	
	private Vector2 _currentVelocity = Vector2.Zero;
    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		float dt = (float)delta;

		Vector2 inputDir = Input.GetVector("Left", "Right", "Up", "Down");
		Vector2 targetVelocity = inputDir * MaxSpeed / (Zoom/2);

        float weight = 1.0f - Mathf.Exp(-Acceleration * dt);
        _currentVelocity = _currentVelocity.Lerp(targetVelocity, weight);

        GlobalPosition += _currentVelocity * dt;

		if (Input.IsActionJustPressed("ZoomIn"))
		{
			Zoom *= ZoomStep;
		}
		if (Input.IsActionJustPressed("ZoomOut"))
		{
			Zoom /= ZoomStep;
		}
		
		Zoom = Zoom.Clamp(ZoomMin, ZoomMax);
    }
}
