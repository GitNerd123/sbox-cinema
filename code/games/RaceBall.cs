using System;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>Ball Race: you run inside a glass ball. Reach the end of every level, don't fall off.</summary>
public sealed class RaceBall : GameBall
{
	public const float BallRadius = 40f;

	[Property] public float Acceleration { get; set; } = 430f;
	[Property] public float MaxSpeed { get; set; } = 560f;

	public override float Radius => BallRadius;
	protected override float CameraDistance => 250f;

	public int Level { get; private set; }
	public int Gems { get; private set; }
	public float Seconds => _sinceStarted;

	private RaceCourse Race => Course as RaceCourse;
	private TimeSince _sinceStarted;
	private bool _finished;

	protected override void BuildLooks()
	{
		AddSphere( GameObject, Radius, "materials/ball_glass.vmat", RiderColour, Vector3.One );
		AddSphere( GameObject, Radius * 1.006f, "materials/glow_tint.vmat", (RiderColour * 0.6f).WithAlpha( 1f ), new Vector3( 1f, 1f, 0.05f ) );
	}

	protected override void Begin()
	{
		_sinceStarted = 0;
		Race.ShowGems();
		StartLevel( 0 );
	}

	private void StartLevel( int level )
	{
		Level = level;
		var start = Race.Levels[level].Start;
		PutAt( start.WorldPosition + Vector3.Up * Radius );
		if ( Player.Local.IsValid() ) Player.Local.EyeAngles = new Angles( 12, start.WorldRotation.Yaw(), 0 );
		Say( $"Level {level + 1}" );
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsMine || _finished || !Race.IsValid() || !Player.Local.IsValid() ) return;

		var player = Player.Local;
		var wish = (Rotation.FromYaw( player.EyeAngles.yaw ) * player.MoveInput.WithZ( 0 )).ClampLength( 1f );
		var velocity = Body.Velocity;
		var push = wish * Acceleration * Time.Delta;
		// Pushing can't go over the top speed, but slopes can.
		if ( (velocity + push).WithZ( 0 ).Length < MaxSpeed || Vector3.Dot( velocity, push ) < 0f ) Body.Velocity = velocity + push;

		var level = Race.Levels[Level];
		foreach ( var gem in level.Components.GetAll<RaceGem>().ToArray() )
		{
			if ( gem.WorldPosition.Distance( WorldPosition ) > Radius + 14f ) continue;
			gem.GameObject.Enabled = false;
			Gems++;
			Sound.Play( "sounds/fun/gem.sound", gem.WorldPosition );
		}

		if ( level.Goal.WorldPosition.Distance( WorldPosition ) < Radius + 45f ) ReachGoal();
		else if ( WorldPosition.z < level.WorldPosition.z - level.FallDepth )
		{
			StartLevel( Level );
			Say( "Oops! Try again" );
			Sound.Play( "sounds/snack/splat.sound", WorldPosition );
		}
	}

	private void ReachGoal()
	{
		Sound.Play( "sounds/fun/score.sound", WorldPosition );
		if ( Level + 1 < Race.Levels.Count )
		{
			StartLevel( Level + 1 );
			return;
		}
		_finished = true;
		Race.RequestFinish( Seconds, Gems );
	}
}
