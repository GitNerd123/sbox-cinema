using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// A seat. Use it to sit, use it again (or jump) to stand. Occupancy is decided by the host
/// ([Rpc.Host]); the seated player's own client then follows <see cref="SeatPosition"/>.
/// The chair faces its GameObject's forward (+X).
/// </summary>
public sealed class CinemaChair : Component, ICinemaUse
{
	/// <summary>Where the player's feet go, relative to this object.</summary>
	[Property] public Vector3 SeatOffset { get; set; } = new Vector3( -2, 0, 14 );
	/// <summary>Where the player is put when standing up, relative to this object.</summary>
	[Property] public Vector3 EjectOffset { get; set; } = new Vector3( 45, 0, 4 );
	/// <summary>Max reach for sitting, measured from the player to the chair.</summary>
	[Property] public float SitRange { get; set; } = 140f;

	/// <summary>Id of the connection sitting here, Guid.Empty when free.</summary>
	[Sync( SyncFlags.FromHost )] public System.Guid OccupantId { get; set; }

	public bool IsOccupied => OccupantId != System.Guid.Empty;
	public Vector3 SeatPosition => WorldTransform.PointToWorld( SeatOffset );
	public Vector3 EjectPosition => WorldTransform.PointToWorld( EjectOffset );

	public string UseText => "sit down";
	public string CannotUseText => "Seat is occupied.";
	public bool ShowCannotUsePrompt => true;
	public bool ToggleUse => true;

	public bool IsUsable( Player user ) => !IsOccupied && !user.IsSeated;

	public bool OnUse( Player user )
	{
		RequestSit( user.GameObject );
		return true; // keep "using" until the player presses use again
	}

	public bool OnStopUse( Player user )
	{
		RequestStand();
		return true;
	}

	[Rpc.Host]
	private void RequestSit( GameObject playerObject )
	{
		var player = playerObject?.GetComponent<Player>();
		if ( !player.IsValid() || player.Network.Owner != Rpc.Caller ) return;
		if ( IsOccupied || player.IsSeated ) return;
		if ( player.WorldPosition.Distance( WorldPosition ) > SitRange ) return;

		OccupantId = Rpc.CallerId;
	}

	[Rpc.Host]
	private void RequestStand()
	{
		if ( OccupantId != Rpc.CallerId ) return;
		OccupantId = System.Guid.Empty;
	}

	protected override void OnUpdate()
	{
		// Free the seat if the sitter left.
		if ( !Networking.IsHost && Networking.IsActive ) return;
		if ( IsOccupied && !Connection.All.Any( c => c.Id == OccupantId ) )
			OccupantId = System.Guid.Empty;
	}
}
