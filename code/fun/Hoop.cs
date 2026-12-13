using System.Collections.Generic;
using Sandbox;

namespace Cinema;

/// <summary>Counts a <see cref="PlayBall"/> dropping through this point, shows the score on a <see cref="TextRenderer"/>.</summary>
public sealed class Hoop : Component
{
	[Property] public float Radius { get; set; } = 15f;
	[Property] public TextRenderer Board { get; set; }

	[Sync( SyncFlags.FromHost )] public int Score { get; set; }

	private readonly Dictionary<PlayBall, float> _height = new();
	private TimeSince _sinceScore = 10;

	protected override void OnUpdate()
	{
		if ( Board.IsValid() ) Board.Text = Score.ToString( "00" );
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost ) return;

		foreach ( var ball in Scene.GetAllComponents<PlayBall>() )
		{
			var offset = ball.WorldPosition - WorldPosition;
			if ( !_height.TryGetValue( ball, out var before ) ) before = -1f;
			_height[ball] = offset.z;
			if ( before <= 0f || offset.z > 0f || offset.WithZ( 0 ).Length > Radius || _sinceScore < 0.5f ) continue;

			_sinceScore = 0;
			Score = (Score + 1) % 100;
			Cheer();
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void Cheer() => Sound.Play( "sounds/fun/score.sound", WorldPosition );
}
