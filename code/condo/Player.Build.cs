using System;
using System.Linq;
using Sandbox;
using Cinema.UI;

namespace Cinema;

/// <summary>
/// Furnishing your own condo. Open the menu (Menu key), pick something, aim, place it. With empty hands you
/// pick up what stands there already. Local only: the host gets the final position.
/// </summary>
public sealed partial class Player
{
	public bool IsBuilding { get; private set; }
	/// <summary>What is in our hands, null with empty hands.</summary>
	public FurnitureItem Held { get; private set; }
	/// <summary>The piece we are moving, null when the held item comes from the inventory.</summary>
	public Furniture Moving { get; private set; }
	/// <summary>The piece we are looking at with empty hands.</summary>
	public Furniture BuildTarget { get; private set; }
	public bool CanPlaceHere { get; private set; }

	private GameObject _ghost;
	private bool _ghostGreen;
	private float _buildYaw;
	private float _buildLift;

	public bool CanBuild => !IsSeated && Condo.Mine is { } condo && condo.Contains( WorldPosition, 20f );

	/// <summary>Take something in hand, or null for empty hands, to move what is already there.</summary>
	public void StartBuild( string key )
	{
		DropHeld();
		if ( !CanBuild ) return;
		IsBuilding = true;
		_buildLift = 0;
		Held = FurnitureCatalog.Get( key );
	}

	public void EndBuild()
	{
		DropHeld();
		IsBuilding = false;
		BuildTarget = null;
	}

	private void DropHeld()
	{
		if ( Moving.IsValid() ) SetShown( Moving, true );
		Moving = null;
		Held = null;
		_ghost?.Destroy();
		_ghost = null;
	}

	private static void SetShown( Furniture piece, bool shown )
	{
		foreach ( var child in piece.GameObject.Children ) child.Enabled = shown;
	}

	private void TickBuild()
	{
		if ( Input.Pressed( "Menu" ) && (!IsMenuOpen || ActiveMenu == BuildMenu.Instance) )
		{
			EndBuild();
			ToggleMenu( BuildMenu.Instance );
			return;
		}

		if ( !IsBuilding || IsMenuOpen ) return;
		if ( !CanBuild )
		{
			EndBuild();
			return;
		}

		if ( Held == null ) LookForPiece( Condo.Mine );
		else HoldPiece( Condo.Mine );
	}

	private void LookForPiece( Condo condo )
	{
		var hit = Scene.Trace.Ray( AimRay, 420f ).IgnoreGameObjectHierarchy( GameObject ).Run();
		BuildTarget = hit.GameObject?.Components.GetInAncestorsOrSelf<Furniture>();

		// Rugs and candles have no collision: take the closest one to where we look.
		if ( !BuildTarget.IsValid() && hit.Hit )
		{
			BuildTarget = condo.Pieces.Where( p => p.Item is { Solid: false } && p.WorldPosition.Distance( hit.HitPosition ) < 45f )
				.OrderBy( p => p.WorldPosition.Distance( hit.HitPosition ) ).FirstOrDefault();
		}
		if ( !BuildTarget.IsValid() || BuildTarget.CondoNumber != condo.Number )
		{
			BuildTarget = null;
			return;
		}

		if ( Input.Pressed( "attack2" ) )
		{
			condo.RequestStore( BuildTarget );
			BuildTarget = null;
			return;
		}
		if ( !Input.Pressed( "attack1" ) ) return;

		Held = BuildTarget.Item;
		Moving = BuildTarget;
		BuildTarget = null;
		_buildYaw = Held.Spot == FurnitureSpot.Wall ? 0f : MathF.Round( (Moving.WorldRotation.Yaw() - condo.WorldRotation.Yaw()) / 3f ) * 3f;
		_buildLift = 0;
		SetShown( Moving, false );
	}

	private void HoldPiece( Condo condo )
	{
		if ( Input.Pressed( "attack2" ) || (Moving is not null && !Moving.IsValid()) )
		{
			DropHeld();
			return;
		}

		var fine = Input.Down( "Walk" );
		var wheel = Input.MouseWheel.y;
		if ( Input.Down( "Run" ) ) _buildLift = MathX.Clamp( _buildLift + wheel * (fine ? 1f : 4f), 0f, condo.Size.z );
		else _buildYaw += wheel * (fine ? 3f : 15f);
		if ( Input.Pressed( "reload" ) ) _buildYaw += 90f;

		var position = AimSpot( condo, fine, out var rotation );
		ShowGhost( condo.WorldTransform.PointToWorld( position ), condo.WorldRotation * rotation );

		if ( !Input.Pressed( "attack1" ) || !CanPlaceHere ) return;

		if ( Moving.IsValid() )
		{
			condo.RequestMove( Moving, position, rotation.Angles() );
			DropHeld();
			return;
		}

		var left = CountItem( Held.Key ) - 1;
		condo.RequestPlace( Held.Key, position, rotation.Angles() );
		if ( left <= 0 ) DropHeld(); // otherwise keep going, for laying floors and walls
	}

	private void ShowGhost( Vector3 position, Rotation rotation )
	{
		var isNew = !_ghost.IsValid();
		if ( isNew )
		{
			_ghost = new GameObject( true, "Ghost" ) { NetworkMode = NetworkMode.Never };
			Furniture.BuildLooks( _ghost, Held, false );
		}
		_ghost.WorldPosition = position;
		_ghost.WorldRotation = rotation;
		if ( !isNew && _ghostGreen == CanPlaceHere ) return;

		_ghostGreen = CanPlaceHere;
		var tint = CanPlaceHere ? new Color( 0.5f, 1f, 0.6f ) : new Color( 1f, 0.3f, 0.3f );
		foreach ( var renderer in _ghost.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) ) renderer.Tint = tint;
		foreach ( var mesh in _ghost.Components.GetAll<MeshComponent>( FindMode.EverythingInSelfAndDescendants ) ) mesh.Color = tint;
	}

	/// <summary>Where the held piece would go, relative to the condo.</summary>
	private Vector3 AimSpot( Condo condo, bool fine, out Rotation rotation )
	{
		rotation = Rotation.FromYaw( _buildYaw );
		var hit = Scene.Trace.Ray( AimRay, 420f ).IgnoreGameObjectHierarchy( GameObject ).Run();
		var spot = condo.WorldTransform.PointToLocal( hit.EndPosition );
		var normal = condo.WorldRotation.Inverse * hit.Normal;
		CanPlaceHere = hit.Hit;

		if ( Held.Spot == FurnitureSpot.Wall )
		{
			CanPlaceHere &= MathF.Abs( normal.z ) < 0.3f;
			if ( CanPlaceHere ) rotation = Rotation.LookAt( normal.WithZ( 0 ) ) * Rotation.FromRoll( _buildYaw );
			if ( !fine ) spot.z = MathF.Round( spot.z / 4f ) * 4f;
		}
		else
		{
			if ( hit.Hit && normal.z < 0.7f )
			{
				// Looking at the side of something: stand it in front of that, on whatever is below.
				var depth = Held.Model == null ? MathF.Min( Held.Size.x, Held.Size.y ) / 2f : 20f;
				var from = hit.EndPosition + hit.Normal.WithZ( 0 ).Normal * depth + Vector3.Up * 2f;
				var down = Scene.Trace.Ray( from, from + Vector3.Down * 400f ).IgnoreGameObjectHierarchy( GameObject ).Run();
				CanPlaceHere = down.Hit;
				spot = condo.WorldTransform.PointToLocal( down.EndPosition );
			}
			if ( !fine )
			{
				spot.x = MathF.Round( spot.x / 4f ) * 4f;
				spot.y = MathF.Round( spot.y / 4f ) * 4f;
			}
			spot.z = MathF.Max( 0f, spot.z );
		}

		spot += Vector3.Up * _buildLift;
		CanPlaceHere &= condo.Contains( condo.WorldTransform.PointToWorld( spot ) ) && (Moving.IsValid() || condo.PieceCount < Condo.MaxPieces);
		return spot;
	}
}
