using System;
using System.Linq;
using Sandbox;

namespace Cinema;

public sealed partial class Player
{
	/// <summary>The ball this player is playing with, or null.</summary>
	public GameBall Ball { get; private set; }
	public bool InGame => Ball.IsValid();

	private GameCourse _lastCourse;

	private void UpdateBall()
	{
		var id = Network.Owner?.Id ?? Connection.Local?.Id ?? Guid.Empty;
		if ( !InGame ) Ball = id == Guid.Empty ? null : Scene.GetAllComponents<GameBall>().FirstOrDefault( b => b.RiderId == id );

		if ( Body.IsValid() ) Body.Enabled = !(InGame && Ball.HidesRider);
		if ( IsProxy ) return;

		if ( InGame )
		{
			if ( _lastCourse.IsValid() ) return;
			_lastCourse = Ball.Course;
			EndBuild();
			return;
		}

		// The ball is gone: back to where the game was started.
		if ( !_lastCourse.IsValid() ) return;
		if ( _lastCourse.Exit.IsValid() ) Teleport( _lastCourse.Exit.WorldPosition, _lastCourse.Exit.WorldRotation.Yaw() );
		_lastCourse = null;
	}
}
