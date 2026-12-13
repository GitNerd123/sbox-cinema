using Sandbox;

namespace Cinema;

/// <summary>Next to a <see cref="CinemaChair"/> on a toilet: left click while seated does the business, for everyone to hear.</summary>
public sealed class ToiletSeat : Component
{
	[Property] public SoundEvent Business { get; set; }

	private TimeSince _since = 10;

	protected override void OnUpdate()
	{
		var player = Player.Local;
		if ( !player.IsValid() || player.Seat?.GameObject != GameObject || player.HasSnack || player.IsMenuOpen ) return;
		if ( !Input.Pressed( "attack1" ) || _since < 0.8f ) return;

		_since = 0;
		Play();
	}

	[Rpc.Broadcast]
	private void Play()
	{
		if ( Business != null ) Sound.Play( Business, WorldPosition + Vector3.Up * 16f );
	}
}
