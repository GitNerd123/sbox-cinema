using Sandbox;

namespace Cinema;

/// <summary>
/// A ball to mess around with: walk into it to push it, use it to launch it where you look.
/// The host runs the physics. It goes home when it gets lost or nobody has touched it for a while.
/// </summary>
public sealed class PlayBall : Component, ICinemaUse
{
	[Property] public Rigidbody Body { get; set; }
	[Property] public float Radius { get; set; } = 7f;
	[Property] public float ThrowSpeed { get; set; } = 420f;
	[Property] public float LostDistance { get; set; } = 700f;

	private Vector3 _home;
	private TimeSince _sinceTouched = 0;
	private TimeSince _sinceKick = 10;

	public string UseText => "throw the ball";
	public bool IsUsable( Player user ) => !user.IsSeated;

	public bool OnUse( Player user )
	{
		RequestThrow( user.GameObject, user.EyeRotation.Forward );
		return false;
	}

	protected override void OnStart()
	{
		_home = WorldPosition;
		Body ??= Components.Get<Rigidbody>();
	}

	[Rpc.Host]
	private void RequestThrow( GameObject playerObject, Vector3 direction )
	{
		var player = playerObject?.GetComponent<Player>();
		if ( !player.IsValid() || player.Network.Owner != Rpc.Caller || direction.IsNearZeroLength ) return;
		if ( player.WorldPosition.Distance( WorldPosition ) > 160f ) return;

		WorldPosition = player.EyePosition + direction.Normal * 30f;
		Body.Velocity = direction.Normal * ThrowSpeed + Vector3.Up * 130f;
		Body.AngularVelocity = Vector3.Random * 6f;
		_sinceTouched = 0;
		KickSound();
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !Body.IsValid() ) return;

		// Players move with a character controller, which physics does not push with.
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			if ( player.IsSeated ) continue;
			var away = WorldPosition - player.WorldPosition;
			if ( away.z < -5f || away.z > 76f || away.WithZ( 0 ).Length > 17f + Radius ) continue;

			var walking = player.Controller.IsValid() ? player.Controller.Velocity.WithZ( 0 ) : Vector3.Zero;
			Body.Velocity = away.WithZ( 0 ).Normal * (60f + walking.Length * 1.25f) + Vector3.Up * (20f + walking.Length * 0.25f);
			_sinceTouched = 0;
			if ( _sinceKick > 0.3f && walking.Length > 60f )
			{
				_sinceKick = 0;
				KickSound();
			}
		}

		if ( WorldPosition.Distance( _home ) > LostDistance || (_sinceTouched > 45f && WorldPosition.Distance( _home ) > 60f) )
		{
			WorldPosition = _home;
			Body.Velocity = Vector3.Down * 20f; // not zero: a sleeping body would hang in the air
			_sinceTouched = 0;
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void KickSound() => Sound.Play( "sounds/fun/kick.sound", WorldPosition );
}
