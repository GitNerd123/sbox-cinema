using System;
using Sandbox;

namespace Cinema;

/// <summary>An obstacle that slides to and fro. Runs on every client from the same clock.</summary>
public sealed class Slider : Component
{
	[Property] public Vector3 Travel { get; set; } = new( 0, 120, 0 );
	[Property] public float Seconds { get; set; } = 4f;
	[Property] public float Phase { get; set; }

	private Vector3 _home;

	protected override void OnStart() => _home = LocalPosition;

	protected override void OnFixedUpdate() =>
		LocalPosition = _home + Travel * MathF.Sin( (Time.Now / Seconds + Phase) * MathF.PI * 2f );
}

/// <summary>An obstacle that turns.</summary>
public sealed class Spinner : Component
{
	[Property] public float DegreesPerSecond { get; set; } = 60f;

	protected override void OnFixedUpdate() => LocalRotation = Rotation.FromYaw( Time.Now * DegreesPerSecond % 360f );
}
