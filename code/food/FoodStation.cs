using Sandbox;

namespace Cinema;

/// <summary>
/// A hands-on way to get a snack. Press use to start (the host takes the money), play with the mouse buttons,
/// press use again to take the result. One player at a time; walk away and it stays there for anyone to ruin.
/// The host runs the simulation, the player only sends what their hands do.
/// </summary>
public abstract class FoodStation : Component, ICinemaUse
{
	/// <summary>The station the local player is busy with, for the HUD.</summary>
	public static FoodStation Active => Player.Local?.Using as FoodStation is { IsBusy: true } station ? station : null;

	[Property] public int Price { get; set; } = 5;

	/// <summary>Something is being made here.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsBusy { get; set; }

	public abstract string Title { get; }
	public abstract string Hint { get; }
	protected abstract string StartText { get; }
	protected abstract string TakeText { get; }

	public string UseText => IsBusy ? TakeText : $"{StartText} (${Price})";
	public string CannotUseText => $"You need ${Price}.";
	public bool ShowCannotUsePrompt => true;
	public bool ToggleUse => true;

	public bool IsUsable( Player user ) => IsBusy || user.CanAfford( Price );

	public bool OnUse( Player user )
	{
		if ( IsBusy ) // left behind by somebody: take it over
			return true;

		RequestStart( user.GameObject );
		return true;
	}

	public bool OnStopUse( Player user )
	{
		// Walking away also ends the use; only take the food when still standing here.
		if ( IsBusy && user.WorldPosition.Distance( WorldPosition.WithZ( user.WorldPosition.z ) ) < 110f )
			RequestTake( user.GameObject );
		Released();
		return true;
	}

	protected virtual void Released() { }
	/// <summary>Host: get ready for a new one.</summary>
	protected abstract void Begin();
	/// <summary>Host: hand over the result.</summary>
	protected abstract void Finish( Player player );

	protected bool IsMine => ReferenceEquals( Active, this );

	private static Player Caller( GameObject playerObject )
	{
		var player = playerObject?.GetComponent<Player>();
		return player.IsValid() && player.Network.Owner == Rpc.Caller ? player : null;
	}

	[Rpc.Host]
	private void RequestStart( GameObject playerObject )
	{
		var player = Caller( playerObject );
		if ( player == null || IsBusy || !player.CanAfford( Price ) || player.WorldPosition.Distance( WorldPosition ) > 200f ) return;
		player.TakeMoney( Price );
		IsBusy = true;
		Begin();
	}

	[Rpc.Host]
	private void RequestTake( GameObject playerObject )
	{
		var player = Caller( playerObject );
		if ( player == null || !IsBusy || player.WorldPosition.Distance( WorldPosition ) > 200f ) return;
		IsBusy = false;
		Finish( player );
	}

	/// <summary>Host: give the snack and tell everyone nearby how it went.</summary>
	protected void Give( Player player, SnackKind kind, int bites, string verdict, int tip, string sound )
	{
		if ( bites > 0 )
		{
			player.GiveSnack( kind );
			player.SnackLeft = bites;
		}
		if ( tip > 0 ) player.AddMoney( tip );
		Verdict( player, tip > 0 ? $"{verdict}  +${tip}" : verdict, sound );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void Verdict( Player player, string text, string sound )
	{
		Sound.Play( sound, WorldPosition + Vector3.Up * 20f );
		if ( player.IsValid() && player == Player.Local ) LastVerdict = (text, 0);
	}

	/// <summary>The last result, the HUD shows it for a few seconds.</summary>
	public static (string Text, TimeSince Age) LastVerdict { get; private set; } = (null, 100);

	/// <summary>Keeps a short recording going while something happens.</summary>
	protected static void Loop( ref SoundHandle handle, string sound, Vector3 position, float volume )
	{
		if ( volume <= 0.01f )
		{
			handle?.Stop( 0.15f );
			handle = null;
			return;
		}
		if ( handle == null || handle.IsStopped ) handle = Sound.Play( sound, position );
		if ( handle != null ) handle.Volume = volume;
	}
}
