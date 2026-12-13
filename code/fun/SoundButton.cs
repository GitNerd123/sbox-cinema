using Sandbox;

namespace Cinema;

/// <summary>Anything that just makes a noise for everyone when used: piano, arcade cabinet, flush handle, bell.</summary>
public sealed class SoundButton : Component, ICinemaUse
{
	[Property] public SoundEvent Sound { get; set; }
	[Property] public string Text { get; set; } = "use";
	[Property] public float Cooldown { get; set; } = 0.15f;
	/// <summary>Where the sound comes from, relative to this object.</summary>
	[Property] public Vector3 Offset { get; set; } = Vector3.Up * 30f;

	private TimeSince _sinceUsed = 100;

	public string UseText => Text;
	public bool IsUsable( Player user ) => _sinceUsed > Cooldown;

	public bool OnUse( Player user )
	{
		_sinceUsed = 0;
		Play();
		return false;
	}

	[Rpc.Broadcast]
	private void Play()
	{
		if ( Sound != null ) Sandbox.Sound.Play( Sound, WorldTransform.PointToWorld( Offset ) );
	}
}
