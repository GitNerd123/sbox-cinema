using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

public sealed class GolfHole : Component
{
	[Property] public GameObject Tee { get; set; }
	[Property] public GameObject Cup { get; set; }
	[Property] public int Par { get; set; } = 3;
	[Property] public float FallDepth { get; set; } = 60f;
}

public sealed class GolfCourse : GameCourse
{
	[Property] public List<GolfHole> Holes { get; set; } = new();

	public override string Title => "Minigolf";
	protected override float MinSeconds => 8f;
	protected override Vector3 StartPosition => Holes[0].Tee.WorldPosition + Vector3.Up * 6f;

	private float _best = float.MaxValue;

	protected override GameBall AddBall( GameObject go )
	{
		var ball = go.Components.Create<GolfBall>();
		ball.Body = GameBall.AddPhysics( go, GolfBall.BallRadius, 5f );
		ball.Body.LinearDamping = 0.45f;
		ball.Body.AngularDamping = 0.6f;
		var collider = go.Components.Get<SphereCollider>();
		collider.Elasticity = 0.75f;
		collider.Friction = 0.3f;
		return ball;
	}

	protected override int Judge( string name, float score, int extra, out string result )
	{
		var par = Holes.Sum( h => h.Par );
		var strokes = Math.Max( Holes.Count, (int)score );
		result = $"in {strokes} strokes (par {par})";
		if ( strokes < _best )
		{
			_best = strokes;
			BestText = $"{name}  {strokes} strokes";
		}
		return Math.Max( 20, 120 + (par - strokes) * 15 );
	}
}
