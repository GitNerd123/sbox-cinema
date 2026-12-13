using Sandbox;

namespace Cinema;

/// <summary>Put on anything with a collider (machine, tap, tub on the counter): one press of use buys a snack, the host takes the money.</summary>
public sealed class SnackStand : Component, ICinemaUse
{
	[Property] public SnackKind Kind { get; set; } = SnackKind.Popcorn;

	private TimeSince _sinceRequest = 10;

	private SnackInfo Info => SnackInfo.Get( Kind );
	private bool IsFull( Player user ) => user.Snack == Kind && user.SnackLeft >= Info.Bites;

	public string UseText => $"{(Player.Local?.Snack == Kind ? "refill your" : "buy a")} {Info.Name.ToLower()} (${Info.Price})".Replace( "a popcorn", "popcorn" );
	public string CannotUseText => Player.Local is { } user && IsFull( user ) ? $"Left click to {Info.Verb} it first." : $"{Info.Name} costs ${Info.Price}.";
	public bool ShowCannotUsePrompt => true;

	public bool IsUsable( Player user ) => Info != null && !IsFull( user ) && user.CanAfford( Info.Price );

	public bool OnUse( Player user )
	{
		// The snack arrives a moment later from the host, don't pay twice meanwhile.
		if ( _sinceRequest > 0.5f )
		{
			_sinceRequest = 0;
			RequestBuy( user.GameObject );
		}
		return false;
	}

	[Rpc.Host]
	private void RequestBuy( GameObject playerObject )
	{
		var player = playerObject?.GetComponent<Player>();
		if ( !player.IsValid() || player.Network.Owner != Rpc.Caller ) return;
		if ( !IsUsable( player ) || player.WorldPosition.Distance( WorldPosition ) > 200f ) return;

		player.TakeMoney( Info.Price );
		player.GiveSnack( Kind );
		BuyEffects();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void BuyEffects()
	{
		Sound.Play( Kind == SnackKind.Popcorn ? "sounds/popcorn/popcorn_eat.sound" : "sounds/snack/serve.sound", WorldPosition + Vector3.Up * 20f );
		if ( Info.Kernels ) SnackProjectile.Kernels( WorldPosition + Vector3.Up * 44f, Vector3.Up * 40f, 14, 40f );
	}
}
