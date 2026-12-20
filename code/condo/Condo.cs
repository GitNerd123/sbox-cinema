using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// One apartment. The host gives every player a free one when they join and puts their saved furniture in it.
/// The origin is the middle of the floor. Only the owner can change things, anyone can visit unless it is locked.
/// </summary>
public sealed class Condo : Component
{
	public const int MaxPieces = 150;

	[Property] public int Number { get; set; } = 1;
	/// <summary>Inside of the room: furniture has to stay in here.</summary>
	[Property] public Vector3 Size { get; set; } = new( 640, 480, 190 );
	/// <summary>Where people arrive.</summary>
	[Property] public GameObject Entrance { get; set; }
	/// <summary>One object per wall / floor look, only the chosen one is shown.</summary>
	[Property] public List<GameObject> Walls { get; set; } = new();
	[Property] public List<GameObject> Floors { get; set; } = new();

	[Sync( SyncFlags.FromHost )] public Guid OwnerId { get; set; }
	[Sync( SyncFlags.FromHost )] public string OwnerName { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool Locked { get; set; }
	[Sync( SyncFlags.FromHost )] public int WallStyle { get; set; }
	[Sync( SyncFlags.FromHost )] public int FloorStyle { get; set; }
	/// <summary>How many pieces there should be, so a client knows when it has received them all.</summary>
	[Sync( SyncFlags.FromHost )] public int PieceCount { get; set; }

	public bool IsTaken => OwnerId != Guid.Empty;
	public bool IsMine => IsTaken && OwnerId == Connection.Local?.Id;
	public bool CanEnter => IsTaken && (IsMine || !Locked);
	public IEnumerable<Furniture> Pieces => Scene.GetAllComponents<Furniture>().Where( f => f.CondoNumber == Number );

	public static IEnumerable<Condo> All => Game.ActiveScene?.GetAllComponents<Condo>().OrderBy( c => c.Number ) ?? Enumerable.Empty<Condo>();
	public static Condo Mine => Game.ActiveScene?.GetAllComponents<Condo>().FirstOrDefault( c => c.IsMine );

	public bool Contains( Vector3 point, float margin = 0f )
	{
		var local = WorldTransform.PointToLocal( point );
		return MathF.Abs( local.x ) <= Size.x / 2f + margin && MathF.Abs( local.y ) <= Size.y / 2f + margin && local.z >= -margin - 1f && local.z <= Size.z + margin;
	}

	protected override void OnUpdate()
	{
		for ( var i = 0; i < Walls.Count; i++ ) if ( Walls[i].IsValid() ) Walls[i].Enabled = i == WallStyle;
		for ( var i = 0; i < Floors.Count; i++ ) if ( Floors[i].IsValid() ) Floors[i].Enabled = i == FloorStyle;

		if ( IsTaken && (Networking.IsHost || !Networking.IsActive) && !Connection.All.Any( c => c.Id == OwnerId ) ) Release();
	}

	// ------------------------------------------------------------------ host

	/// <summary>Host: give a free condo to this player and furnish it.</summary>
	public static void Assign( Player player, SaveData data )
	{
		var condo = All.FirstOrDefault( c => !c.IsTaken );
		if ( condo == null ) return;

		condo.OwnerId = player.Network.Owner.Id;
		condo.OwnerName = player.Network.Owner.DisplayName;
		condo.Locked = data.Locked;
		condo.SetStyle( data.Walls, data.Floor );
		var count = 0;
		foreach ( var piece in data.Pieces )
		{
			if ( !condo.Fits( piece.Position ) )
			{
				player.GiveItem( piece.Key ); // bought is bought
				continue;
			}
			Furniture.Spawn( condo, FurnitureCatalog.Get( piece.Key ), piece.Position, piece.Rotation.ToRotation(), piece.On );
			count++;
		}
		condo.PieceCount = count;
	}

	private void Release()
	{
		foreach ( var piece in Pieces.ToArray() ) piece.GameObject.Destroy();
		SendHome( false );
		OwnerId = Guid.Empty;
		OwnerName = "";
		PieceCount = 0;
		Locked = false;
		SetStyle( 0, 0 );
	}

	private void SetStyle( int walls, int floor )
	{
		WallStyle = Math.Clamp( walls, 0, Math.Max( 0, Walls.Count - 1 ) );
		FloorStyle = Math.Clamp( floor, 0, Math.Max( 0, Floors.Count - 1 ) );
	}

	private bool Fits( Vector3 local )
	{
		return float.IsFinite( local.x ) && float.IsFinite( local.y ) && float.IsFinite( local.z )
			&& MathF.Abs( local.x ) <= Size.x / 2f + 1f && MathF.Abs( local.y ) <= Size.y / 2f + 1f && local.z >= -1f && local.z <= Size.z;
	}

	/// <summary>Host side of an RPC: the owner if it was them who asked, else null.</summary>
	private Player OwnerCalling => IsTaken && Rpc.CallerId == OwnerId ? Player.FromCaller() : null;

	[Rpc.Host]
	public void RequestPlace( string key, Vector3 position, Angles rotation )
	{
		var player = OwnerCalling;
		var item = FurnitureCatalog.Get( key );
		if ( !player.IsValid() || item == null || !Fits( position ) || PieceCount >= MaxPieces || !player.TakeItem( key ) ) return;

		Furniture.Spawn( this, item, position, rotation.ToRotation() );
		PieceCount++;
		PlaceSound( WorldTransform.PointToWorld( position ) );
	}

	[Rpc.Host]
	public void RequestMove( Furniture piece, Vector3 position, Angles rotation )
	{
		if ( !OwnerCalling.IsValid() || !piece.IsValid() || piece.CondoNumber != Number || !Fits( position ) ) return;
		piece.WorldPosition = WorldTransform.PointToWorld( position );
		piece.WorldRotation = WorldRotation * rotation.ToRotation();
		PlaceSound( piece.WorldPosition );
	}

	/// <summary>Back into the owner's inventory.</summary>
	[Rpc.Host]
	public void RequestStore( Furniture piece )
	{
		var player = OwnerCalling;
		if ( !player.IsValid() || !piece.IsValid() || piece.CondoNumber != Number || piece.Item == null ) return;
		player.GiveItem( piece.Key );
		piece.CondoNumber = 0; // destroyed at the end of the frame, a second request must not find it
		piece.GameObject.Destroy();
		PieceCount--;
		PlaceSound( piece.WorldPosition );
	}

	[Rpc.Host]
	public void RequestStyle( int walls, int floor )
	{
		if ( OwnerCalling.IsValid() ) SetStyle( walls, floor );
	}

	[Rpc.Host]
	public void RequestLock( bool locked )
	{
		if ( OwnerCalling.IsValid() ) Locked = locked;
	}

	[Rpc.Host]
	public void RequestSendHome()
	{
		if ( OwnerCalling.IsValid() ) SendHome( true );
	}

	/// <summary>Visitors go back to the plaza.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void SendHome( bool keepOwner )
	{
		var player = Player.Local;
		if ( !player.IsValid() || (keepOwner && IsMine) || !Contains( player.WorldPosition, 20f ) ) return;
		player.GoToPlaza();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void PlaceSound( Vector3 position ) => Sound.Play( "sounds/snack/cup_hit.sound", position );

	// ------------------------------------------------------------------ local

	/// <summary>Take the local player inside.</summary>
	public void Enter()
	{
		if ( !CanEnter || !Player.Local.IsValid() || !Entrance.IsValid() ) return;
		Player.Local.Teleport( Entrance.WorldPosition, Entrance.WorldRotation.Yaw() );
	}

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Magenta.WithAlpha( 0.6f );
		Gizmo.Draw.LineBBox( new BBox( new Vector3( -Size.x / 2f, -Size.y / 2f, 0 ), new Vector3( Size.x / 2f, Size.y / 2f, Size.z ) ) );
	}
}
