using Sandbox;

namespace Cinema;

/// <summary>Something on show in the furniture store: use it to buy one.</summary>
public sealed class FurnitureDisplay : Component, ICinemaUse
{
	[Property] public string Key { get; set; }

	private TimeSince _sinceRequest = 10;
	private FurnitureItem Item => FurnitureCatalog.Get( Key );

	public string UseText
	{
		get
		{
			var owned = Player.Local?.CountItem( Key ) ?? 0;
			return $"buy a {Item.Name} (${Item.Price})" + (owned > 0 ? $", you have {owned}" : "");
		}
	}
	public string CannotUseText => $"{Item?.Name} costs ${Item?.Price}.";
	public bool ShowCannotUsePrompt => true;
	public bool IsUsable( Player user ) => Item != null && user.CanAfford( Item.Price );

	public bool OnUse( Player user )
	{
		if ( _sinceRequest < 0.3f ) return false;
		_sinceRequest = 0;
		user.RequestBuy( Key );
		return false;
	}
}
