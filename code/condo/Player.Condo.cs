using System.Linq;
using Sandbox;

namespace Cinema;

public sealed partial class Player
{
	/// <summary>Furniture bought but not standing in the condo.</summary>
	[Sync( SyncFlags.FromHost )] public NetDictionary<string, int> Items { get; set; } = new();

	/// <summary>The host has read this player's save. Nothing is written before that.</summary>
	[Sync( SyncFlags.FromHost )] public bool SaveLoaded { get; set; }

	private SaveData _save;
	private string _written;
	private TimeSince _sinceSave;

	/// <summary>Host side of an RPC: the player who sent it.</summary>
	public static Player FromCaller() => Game.ActiveScene?.GetAllComponents<Player>().FirstOrDefault( p => p.Network.Owner == Rpc.Caller );

	public int CountItem( string key ) => Items.TryGetValue( key, out var count ) ? count : 0;

	/// <summary>Host only.</summary>
	public void GiveItem( string key ) => Items[key] = CountItem( key ) + 1;

	/// <summary>Host only.</summary>
	public bool TakeItem( string key )
	{
		var count = CountItem( key );
		if ( count <= 0 ) return false;
		if ( count == 1 ) Items.Remove( key );
		else Items[key] = count - 1;
		return true;
	}

	[Rpc.Host]
	public void RequestBuy( string key )
	{
		var item = FurnitureCatalog.Get( key );
		if ( item == null || Network.Owner != Rpc.Caller || !SaveLoaded || !CanAfford( item.Price ) || CountItem( key ) >= 99 ) return;
		TakeMoney( item.Price );
		GiveItem( key );
		TradeSound();
	}

	/// <summary>Half the price back.</summary>
	[Rpc.Host]
	public void RequestSell( string key )
	{
		var item = FurnitureCatalog.Get( key );
		if ( item == null || Network.Owner != Rpc.Caller || !TakeItem( key ) ) return;
		AddMoney( item.Price / 2 );
		TradeSound();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void TradeSound() => Sound.Play( "sounds/snack/servicebell.sound", WorldPosition + Vector3.Up * 50f );

	// ------------------------------------------------------------------ saving, on the owner's computer

	private void LoadSave()
	{
		try
		{
			if ( FileSystem.Data.FileExists( SaveData.FileName ) ) _save = FileSystem.Data.ReadJson<SaveData>( SaveData.FileName );
		}
		catch ( System.Exception e )
		{
			// Keep the broken file for rescue instead of writing over it.
			Log.Warning( $"Could not read the condo save: {e.Message}" );
			FileSystem.Data.WriteAllText( "condo-save.broken.json", FileSystem.Data.ReadAllText( SaveData.FileName ) );
		}
		_save ??= SaveData.Starter();
		SendSave( Json.Serialize( _save ) );
	}

	[Rpc.Host]
	private void SendSave( string json )
	{
		if ( SaveLoaded || Network.Owner != Rpc.Caller || json == null || json.Length > 200_000 ) return;
		var data = Json.Deserialize<SaveData>( json )?.Cleaned();
		if ( data == null ) return;

		Money = data.Money;
		foreach ( var (key, count) in data.Items ) Items[key] = count;
		Condo.Assign( this, data );
		SaveLoaded = true;
	}

	private void TickSave()
	{
		if ( !SaveLoaded || _save == null || _sinceSave < 2f ) return;
		_sinceSave = 0;

		if ( Condo.Mine is { } condo )
		{
			// Only when all of it is here: a half received room must not replace the saved one.
			var pieces = condo.Pieces.Where( p => p.Item != null ).ToList();
			if ( pieces.Count != condo.PieceCount ) return;
			_save.Pieces = pieces.Select( p => new SavedPiece
			{
				Key = p.Key,
				Position = condo.WorldTransform.PointToLocal( p.WorldPosition ),
				Rotation = (condo.WorldRotation.Inverse * p.WorldRotation).Angles(),
				On = p.IsOn
			} ).ToList();
			_save.Walls = condo.WallStyle;
			_save.Floor = condo.FloorStyle;
			_save.Locked = condo.Locked;
		}
		_save.Money = Money;
		_save.Items = Items.ToDictionary( i => i.Key, i => i.Value );

		var json = Json.Serialize( _save );
		if ( json == _written ) return;
		_written = json;
		FileSystem.Data.WriteAllText( SaveData.FileName, json );
	}

	// ------------------------------------------------------------------ getting around

	public void Teleport( Vector3 position, float yaw )
	{
		if ( IsUsingSomething ) StopUsing();
		CloseMenu();
		EndBuild();
		WorldPosition = position + Vector3.Up * 2f;
		EyeAngles = new Angles( 0, yaw, 0 );
		if ( Controller.IsValid() ) Controller.Velocity = Vector3.Zero;
		Network.ClearInterpolation();
		Sound.Play( "sounds/fun/teleport.sound", position );
	}

	public void GoToPlaza()
	{
		var elevator = Scene.GetAllComponents<CondoElevator>().FirstOrDefault( e => !e.Condo.IsValid() );
		if ( elevator.IsValid() )
		{
			Teleport( elevator.ArrivePosition, elevator.WorldRotation.Yaw() );
			return;
		}
		if ( Scene.GetAllComponents<SpawnPoint>().FirstOrDefault() is { } spawn ) Teleport( spawn.WorldPosition, spawn.WorldRotation.Yaw() );
	}
}
