using System;
using Sandbox;

namespace Cinema;

/// <summary>
/// A thrown snack. The host flies it; on a hard hit (or on somebody's head) it bursts for everyone
/// and leaves its litter rolling around for a while.
/// </summary>
public sealed class SnackProjectile : Component, Component.ICollisionListener
{
	private const float BreakSpeed = 120f;

	public Player Thrower { get; set; }
	public SnackKind Kind { get; set; } = SnackKind.Popcorn;

	private TimeSince _age = 0;
	private bool _burst;

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || _burst ) return;

		// Players move with a character controller, which physics does not collide with: test them by hand.
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			if ( player == Thrower ) continue;
			var local = WorldPosition - player.WorldPosition;
			if ( local.z > 0 && local.z < 80 && local.WithZ( 0 ).Length < 22 )
			{
				Burst();
				return;
			}
		}

		if ( _age > 10 ) Burst();
	}

	void ICollisionListener.OnCollisionStart( Collision collision )
	{
		if ( IsProxy || _burst ) return;
		if ( collision.Contact.Speed.Length > BreakSpeed ) Burst();
	}

	private void Burst()
	{
		_burst = true;
		var body = Components.Get<Rigidbody>();
		BurstEffects( Kind, WorldPosition, WorldRotation, body.IsValid() ? body.Velocity : Vector3.Zero );
		GameObject.Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private static void BurstEffects( SnackKind kind, Vector3 position, Rotation rotation, Vector3 velocity )
	{
		var info = SnackInfo.Get( kind );
		Sound.Play( info.BurstSound, position );
		if ( info.Kernels ) Kernels( position + Vector3.Up * 4f, velocity * 0.2f + Vector3.Up * 60f, 90, 170f );
		if ( info.EmptyModel == null ) return;

		var tub = new GameObject( true, $"Empty {info.Name}" ) { WorldPosition = position, WorldRotation = rotation, WorldScale = info.WorldScale, NetworkMode = NetworkMode.Never };
		var model = Model.Load( info.EmptyModel );
		tub.Components.Create<ModelRenderer>().Model = model;
		tub.Components.Create<ModelCollider>().Model = model;
		var body = tub.Components.Create<Rigidbody>();
		body.Velocity = velocity * 0.3f + Vector3.Up * 80f;
		body.AngularVelocity = Vector3.Random * 8f;
		tub.Components.Create<SnackLitter>().Seconds = 20f;
	}

	/// <summary>A puff of popcorn that bounces and settles. Cosmetic, spawned on each client.</summary>
	public static void Kernels( Vector3 position, Vector3 velocity, int count, float spread )
	{
		var go = new GameObject( true, "Popcorn Kernels" ) { WorldPosition = position, NetworkMode = NetworkMode.Never };
		var effect = go.Components.Create<ParticleEffect>();
		effect.MaxParticles = count;
		effect.Lifetime = new ParticleFloat( 5f, 8f );
		effect.ApplyShape = true; // without this Scale is ignored
		effect.Scale = new ParticleFloat( 0.32f, 0.5f );
		effect.ApplyColor = true;
		effect.Tint = new Color( 0.8f, 0.74f, 0.6f );
		effect.StartVelocity = new ParticleFloat( spread * 0.2f, spread );
		effect.InitialVelocity = new ParticleVector3 { X = velocity.x, Y = velocity.y, Z = velocity.z };
		effect.Force = true;
		effect.ForceDirection = Vector3.Down;
		effect.ForceScale = 500f;
		effect.Collision = true;
		effect.CollisionRadius = 0.6f;
		effect.Bounce = 0.35f;
		effect.Friction = 2f;
		effect.ApplyRotation = true;
		effect.Pitch = new ParticleFloat( 0f, 360f );
		effect.Yaw = new ParticleFloat( 0f, 360f );
		effect.Roll = new ParticleFloat( 0f, 360f );

		var renderer = go.Components.Create<ParticleModelRenderer>();
		renderer.Choices.Clear(); // a new renderer starts with a dev box in the list
		renderer.Choices.Add( Model.Load( "models/popcorn/low/popcorn_piece_01_low.vmdl" ) );
		renderer.CastShadows = false;

		var emitter = go.Components.Create<ParticleSphereEmitter>();
		emitter.Radius = 3f;
		emitter.Burst = count;
		emitter.Rate = 0;
		emitter.Loop = false;
		emitter.Duration = 1f;
		emitter.DestroyOnEnd = false;
		go.Components.Create<SnackLitter>().Seconds = 9f;
	}
}

/// <summary>Cleans up dropped tubs, cups and kernels.</summary>
public sealed class SnackLitter : Component
{
	public float Seconds { get; set; } = 10f;
	private TimeSince _age = 0;

	protected override void OnUpdate()
	{
		if ( _age > Seconds ) GameObject.Destroy();
	}
}
