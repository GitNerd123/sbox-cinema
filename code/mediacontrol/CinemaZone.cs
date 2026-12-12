using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// A theater room volume. Standing inside links a player to <see cref="Controller"/> (the screen):
/// the HUD shows what is playing and the movie queue acts on this screen.
/// Replaces the old trigger-based <c>CinemaZone</c>; a plain box test works for every player on the host.
/// </summary>
public sealed class CinemaZone : Component
{
	[Property] public MediaController Controller { get; set; }
	[Property] public Vector3 Size { get; set; } = new Vector3( 800, 800, 250 );

	public bool Contains( Vector3 point )
	{
		var local = WorldTransform.PointToLocal( point );
		return BBox.FromPositionAndSize( Vector3.Zero, Size ).Contains( local );
	}

	public static CinemaZone Find( Vector3 point )
	{
		var scene = Game.ActiveScene;
		return scene?.GetAllComponents<CinemaZone>().FirstOrDefault( z => z.Enabled && z.Contains( point ) );
	}

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Cyan.WithAlpha( 0.6f );
		Gizmo.Draw.LineBBox( BBox.FromPositionAndSize( Vector3.Zero, Size ) );
	}
}
