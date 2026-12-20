using System;
using Sandbox;

namespace Cinema;

/// <summary>Slow floating, for clouds and lanterns. Looks only, so nothing people stand on.</summary>
public sealed class Drift : Component
{
	[Property] public Vector3 Distance { get; set; } = new( 0, 60f, 20f );
	[Property] public float Seconds { get; set; } = 40f;
	[Property] public float Phase { get; set; }

	private Vector3 _home;

	protected override void OnStart() => _home = LocalPosition;

	protected override void OnUpdate()
	{
		var t = (Time.Now / Seconds + Phase) * MathF.PI * 2f;
		LocalPosition = _home + new Vector3( MathF.Sin( t * 0.7f ), MathF.Sin( t ), MathF.Cos( t * 1.3f ) ) * Distance;
	}
}
