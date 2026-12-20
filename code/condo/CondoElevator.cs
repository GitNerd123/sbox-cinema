using Sandbox;
using Cinema.UI;

namespace Cinema;

/// <summary>
/// The way to the condos (and back). On the plaza it has no <see cref="Condo"/>; inside a condo it is the front door.
/// </summary>
public sealed class CondoElevator : Component, ICinemaUse
{
	[Property] public Condo Condo { get; set; }
	/// <summary>Where people step out, relative to this object.</summary>
	[Property] public Vector3 ArriveOffset { get; set; } = new( 70, 0, 0 );

	public Vector3 ArrivePosition => WorldTransform.PointToWorld( ArriveOffset );
	public string UseText => Condo.IsValid() ? "leave" : "take the elevator to the condos";

	public bool OnUse( Player user )
	{
		user.OpenMenu( CondoMenu.Instance );
		return false;
	}
}
