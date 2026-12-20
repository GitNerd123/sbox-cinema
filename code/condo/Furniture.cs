using Sandbox;

namespace Cinema;

/// <summary>
/// One piece standing in somebody's condo. Only the key and the position are networked: every client builds
/// the looks and the collision itself. Seats and snack machines need syncing, so the host adds those.
/// </summary>
public sealed class Furniture : Component, ICinemaUse
{
	[Sync( SyncFlags.FromHost )] public string Key { get; set; }
	[Sync( SyncFlags.FromHost )] public int CondoNumber { get; set; }
	[Sync( SyncFlags.FromHost )] public bool IsOn { get; set; } = true;

	public FurnitureItem Item => FurnitureCatalog.Get( Key );

	private GameObject _looks;
	private PointLight _light;

	public string UseText => IsOn ? "switch it off" : "switch it on";
	public bool IsUsable( Player user ) => Item?.Light != null && !user.IsBuilding;

	public bool OnUse( Player user )
	{
		RequestSwitch();
		return false;
	}

	[Rpc.Host]
	private void RequestSwitch()
	{
		var player = Player.FromCaller();
		if ( Item?.Light == null || !player.IsValid() || player.WorldPosition.Distance( WorldPosition ) > 250f ) return;
		IsOn = !IsOn;
	}

	/// <summary>Host: make a piece and show it to everyone.</summary>
	public static void Spawn( Condo condo, FurnitureItem item, Vector3 localPosition, Rotation localRotation, bool isOn = true )
	{
		var go = new GameObject( true, item.Name );
		go.WorldPosition = condo.WorldTransform.PointToWorld( localPosition );
		go.WorldRotation = condo.WorldRotation * localRotation;
		var piece = go.Components.Create<Furniture>();
		piece.Key = item.Key;
		piece.CondoNumber = condo.Number;
		piece.IsOn = isOn;

		if ( item.Snack != SnackKind.None ) go.Components.Create<SnackStand>().Kind = item.Snack;
		foreach ( var seat in item.Seats )
		{
			var chairObject = new GameObject( true, "Seat" ) { Parent = go, LocalPosition = seat };
			var chair = chairObject.Components.Create<CinemaChair>();
			chair.SeatOffset = new Vector3( 0, 0, item.SeatFeet );
			chair.EjectOffset = new Vector3( 42, 0, 4 );
			var box = chairObject.Components.Create<BoxCollider>();
			box.Scale = new Vector3( 28, 28, 20 );
			box.Center = new Vector3( 0, 0, 10 );
		}

		if ( Networking.IsActive ) go.NetworkSpawn( null );
	}

	protected override void OnUpdate()
	{
		if ( !_looks.IsValid() ) Build(); // the key can arrive a moment after the object
		if ( _light.IsValid() ) _light.Enabled = IsOn;
	}

	private void Build()
	{
		if ( Item == null ) return;
		_looks = BuildLooks( GameObject, Item, true );
		if ( Item.Light is not { } colour ) return;

		var small = Item.Price < 20;
		var lightObject = new GameObject( true, "Light" ) { Parent = GameObject, NetworkMode = NetworkMode.Never };
		lightObject.LocalPosition = new Vector3( Item.Spot == FurnitureSpot.Wall ? 14f : 0f, 0, Item.LightHeight );
		_light = lightObject.Components.Create<PointLight>();
		_light.LightColor = colour;
		_light.Intensity = small ? 3f : 6f;
		_light.Radius = small ? 160f : 300f;
		_light.Attenuation = 1f;
		_light.Shadows = false;
	}

	/// <summary>
	/// Builds how an item looks under <paramref name="parent"/>: its front to +X, the origin in the middle of
	/// the bottom (or of the back, for things that hang on a wall).
	/// </summary>
	public static GameObject BuildLooks( GameObject parent, FurnitureItem item, bool solid )
	{
		var go = new GameObject( true, "Looks" ) { Parent = parent, NetworkMode = NetworkMode.Never };
		var hangs = item.Spot == FurnitureSpot.Wall;

		if ( item.Model == null )
		{
			go.LocalPosition = hangs ? new Vector3( item.Size.x / 2f, 0, 0 ) : new Vector3( 0, 0, item.Size.z / 2f );
			WorldBox.Create( go, item.Size, item.Material, item.Tint );
			if ( solid ) go.Components.Create<BoxCollider>().Scale = item.Size;
			return go;
		}

		var model = Model.Load( item.Model );
		var turn = Rotation.FromYaw( -item.Front );
		var bounds = model.Bounds.Rotate( turn );
		go.LocalRotation = turn;
		go.LocalScale = item.Scale;
		go.LocalPosition = -(hangs ? new Vector3( bounds.Mins.x, bounds.Center.y, bounds.Center.z ) : bounds.Center.WithZ( bounds.Mins.z )) * item.Scale;
		if ( !item.Solid ) go.LocalPosition += Vector3.Up * 0.5f; // rugs are paper thin, keep them out of the floor

		var renderer = go.Components.Create<ModelRenderer>();
		renderer.Model = model;
		renderer.Tint = item.Tint;
		if ( item.Skin != null ) renderer.MaterialGroup = item.Skin;
		if ( !solid || !item.Solid ) return go;

		if ( (model.Physics?.Parts.Count ?? 0) > 0 )
		{
			go.Components.Create<ModelCollider>().Model = model;
			return go;
		}
		var box = go.Components.Create<BoxCollider>();
		box.Scale = model.Bounds.Size;
		box.Center = model.Bounds.Center;
		return go;
	}
}
