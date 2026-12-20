using System;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>The ball somebody plays with. While it exists its rider moves along with it and looks at it from behind.</summary>
public abstract class GameBall : Component
{
	[Sync( SyncFlags.FromHost )] public Guid RiderId { get; set; }
	[Sync( SyncFlags.FromHost )] public GameCourse Course { get; set; }
	[Property] public Rigidbody Body { get; set; }

	public TimeSince SinceSpawned { get; private set; } = 0;
	public bool IsMine => RiderId != Guid.Empty && RiderId == Connection.Local?.Id;

	public abstract float Radius { get; }
	public virtual bool HidesRider => false;
	protected abstract float CameraDistance { get; }

	/// <summary>Where the rider's feet go.</summary>
	public Vector3 RiderPosition => WorldPosition + Vector3.Down * (Radius - 4f);

	/// <summary>The last message for the local player and how long ago it was.</summary>
	public static (string Text, TimeSince Age) Notice { get; private set; } = (null, 100);
	protected static void Say( string text ) => Notice = (text, 0);

	/// <summary>Adds the physics every ball needs.</summary>
	public static Rigidbody AddPhysics( GameObject go, float radius, float mass )
	{
		var collider = go.Components.Create<SphereCollider>();
		collider.Radius = radius;
		var body = go.Components.Create<Rigidbody>();
		body.MassOverride = mass;
		return body;
	}

	protected override void OnStart()
	{
		SinceSpawned = 0;
		BuildLooks();
		if ( IsMine ) Begin();
	}

	protected abstract void BuildLooks();
	/// <summary>The rider's client: a fresh game.</summary>
	protected abstract void Begin();

	protected void PutAt( Vector3 position )
	{
		WorldPosition = position;
		Body.Velocity = Vector3.Down; // not zero: a sleeping body would hang in the air
		Body.AngularVelocity = Vector3.Zero;
		Network.ClearInterpolation();
	}

	protected override void OnUpdate()
	{
		if ( IsMine && SinceSpawned > 0.5f && Player.Local is { IsMenuOpen: false } && Input.Pressed( "use" ) ) Course?.RequestLeave();
	}

	/// <summary>The rider's camera: behind the ball, where they look.</summary>
	public void UpdateCamera( CameraComponent camera, Rotation look )
	{
		var centre = WorldPosition + Vector3.Up * Radius;
		var back = Scene.Trace.Ray( centre, centre - look.Forward * CameraDistance )
			.Radius( 6f ).IgnoreGameObjectHierarchy( GameObject ).Run();
		camera.WorldPosition = back.EndPosition;
		camera.WorldRotation = look;
		camera.ZNear = 1f;
	}

	protected static ModelRenderer AddSphere( GameObject parent, float radius, string material, Color tint, Vector3 stretch )
	{
		var model = Model.Load( "models/dev/sphere.vmdl" );
		var go = new GameObject( true, "Looks" ) { Parent = parent, NetworkMode = NetworkMode.Never };
		go.LocalScale = stretch * (radius * 2f / model.Bounds.Size.x);
		var renderer = go.Components.Create<ModelRenderer>();
		renderer.Model = model;
		renderer.MaterialOverride = Material.Load( material );
		renderer.Tint = tint;
		return renderer;
	}

	/// <summary>Everyone their own colour.</summary>
	protected Color RiderColour => new ColorHsv( (RiderId.GetHashCode() & 0xffff) % 360, 0.75f, 1f ).ToColor();
}
