using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>One stretch of Ball Race. Gems are its children.</summary>
public sealed class RaceLevel : Component
{
	[Property] public GameObject Start { get; set; }
	[Property] public GameObject Goal { get; set; }
	/// <summary>This far below the level you have fallen off.</summary>
	[Property] public float FallDepth { get; set; } = 260f;
}

public sealed class RaceGem : Component
{
	protected override void OnUpdate() => LocalRotation = Rotation.FromYaw( Time.Now * 120f );
}

public sealed class RaceCourse : GameCourse
{
	[Property] public List<RaceLevel> Levels { get; set; } = new();
	/// <summary>Faster than this pays a bonus.</summary>
	[Property] public float GoldSeconds { get; set; } = 75f;

	public override string Title => "Ball Race";
	protected override float MinSeconds => 10f;
	protected override Vector3 StartPosition => Levels[0].Start.WorldPosition + Vector3.Up * RaceBall.BallRadius;

	private float _best = float.MaxValue;

	public IEnumerable<RaceGem> AllGems => Levels.SelectMany( l => l.Components.GetAll<RaceGem>( FindMode.EverythingInSelfAndDescendants ) );

	/// <summary>Gems are collected per player, so this is local.</summary>
	public void ShowGems()
	{
		foreach ( var gem in AllGems.ToArray() ) gem.GameObject.Enabled = true;
	}

	protected override GameBall AddBall( GameObject go )
	{
		var ball = go.Components.Create<RaceBall>();
		ball.Body = GameBall.AddPhysics( go, RaceBall.BallRadius, 60f );
		ball.Body.LinearDamping = 0.35f;
		ball.Body.AngularDamping = 0.5f;
		return ball;
	}

	protected override int Judge( string name, float score, int extra, out string result )
	{
		result = $"in {score:0.0} s";
		if ( score < _best )
		{
			_best = score;
			BestText = $"{name}  {score:0.0} s";
		}
		return 100 + Math.Clamp( extra, 0, AllGems.Count() ) * 5 + (score <= GoldSeconds ? 100 : 0);
	}
}
