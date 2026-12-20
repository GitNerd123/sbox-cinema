using System;
using System.Linq;
using Sandbox;
using Cinema.UI;

namespace Cinema;

/// <summary>
/// A mini game people drop in and out of. The host gives everyone who joins a ball and pays at the end;
/// the player's own client runs their ball.
/// </summary>
public abstract class GameCourse : Component
{
	/// <summary>Where people end up when they leave.</summary>
	[Property] public GameObject Exit { get; set; }

	/// <summary>The best result on this server, for the sign and the HUD.</summary>
	[Sync( SyncFlags.FromHost )] public string BestText { get; set; } = "";

	public abstract string Title { get; }
	/// <summary>Nobody can be done faster than this.</summary>
	protected abstract float MinSeconds { get; }
	protected abstract GameBall AddBall( GameObject go );
	protected abstract Vector3 StartPosition { get; }

	/// <summary>Host: what a result pays and how it reads, e.g. "in 48.2 s". Also keeps the record.</summary>
	protected abstract int Judge( string name, float score, int extra, out string result );

	[Rpc.Host]
	public void RequestJoin()
	{
		var player = Player.FromCaller();
		if ( !player.IsValid() || player.IsSeated || Scene.GetAllComponents<GameBall>().Any( b => b.RiderId == Rpc.CallerId ) ) return;

		var go = new GameObject( true, $"{Title} ball" );
		go.WorldPosition = StartPosition + Vector3.Random.WithZ( 0 ) * 20f;
		var ball = AddBall( go );
		ball.RiderId = Rpc.CallerId;
		ball.Course = this;
		if ( Networking.IsActive ) go.NetworkSpawn( Rpc.Caller );
	}

	private GameBall CallerBall() => Scene.GetAllComponents<GameBall>().FirstOrDefault( b => b.RiderId == Rpc.CallerId && b.Course == this );

	[Rpc.Host]
	public void RequestLeave() => CallerBall()?.GameObject.Destroy();

	[Rpc.Host]
	public void RequestFinish( float score, int extra )
	{
		var ball = CallerBall();
		var player = Player.FromCaller();
		if ( !ball.IsValid() || !player.IsValid() || ball.SinceSpawned < MinSeconds || !float.IsFinite( score ) || score <= 0f ) return;

		var pay = Judge( Rpc.Caller.DisplayName, score, extra, out var result );
		player.AddMoney( pay );
		ball.GameObject.Destroy();
		ChatBox.Announce( $"{Rpc.Caller.DisplayName} finished {Title} {result} and won ${pay}" );
	}

	protected override void OnUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost ) return;
		foreach ( var ball in Scene.GetAllComponents<GameBall>().Where( b => b.Course == this ).ToArray() )
			if ( !Connection.All.Any( c => c.Id == ball.RiderId ) ) ball.GameObject.Destroy();
	}
}
