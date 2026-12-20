using Sandbox;

namespace Cinema;

/// <summary>Anyone who drops below this object's height wakes up back here. For maps you can fall off.</summary>
public sealed class FallCatcher : Component
{
	/// <summary>Where people end up, defaults to the spawn point.</summary>
	[Property] public GameObject Destination { get; set; }

	protected override void OnFixedUpdate()
	{
		var player = Player.Local;
		if ( !player.IsValid() || player.Noclip || player.InGame || player.WorldPosition.z > WorldPosition.z ) return;

		var target = Destination.IsValid() ? Destination.WorldPosition : Scene.GetComponentInChildren<SpawnPoint>()?.WorldPosition ?? Vector3.Up * 50f;
		player.WorldPosition = target + Vector3.Up * 10f;
		if ( player.Controller.IsValid() ) player.Controller.Velocity = Vector3.Zero;
	}
}
