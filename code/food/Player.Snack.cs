using System;
using Sandbox;
using Sandbox.Citizen;

namespace Cinema;

/// <summary>
/// The snack in your hand: attack1 takes a bite or a sip, attack2 throws it. Works standing and seated.
/// The host owns what you hold, so it is bought, eaten and thrown through it.
/// </summary>
public sealed partial class Player
{
	private const float EatDelay = 0.85f;

	[Sync( SyncFlags.FromHost )] public SnackKind Snack { get; set; }
	/// <summary>Bites left.</summary>
	[Sync( SyncFlags.FromHost )] public int SnackLeft { get; set; }

	public SnackInfo SnackInfo => SnackInfo.Get( Snack );
	public bool HasSnack => SnackLeft > 0 && SnackInfo != null;

	private GameObject _snackView;
	private GameObject _snackWorld;
	private SnackKind _snackShown;
	private TimeSince _sinceEat = 10;
	private TimeSince _sinceSnackDrawn = 10;
	private Vector3 _snackSway;
	private Angles _lastEyes;
	private float _drunk;

	/// <summary>Host only.</summary>
	public void GiveSnack( SnackKind kind )
	{
		Snack = kind;
		SnackLeft = SnackInfo.Get( kind )?.Bites ?? 0;
	}

	/// <summary>Runs on the owning client.</summary>
	private void TickSnack()
	{
		_drunk = MathX.Clamp( _drunk - Time.Delta / 90f, 0f, 1f );
		// The mouse buttons belong to the grill or the tap while busy there.
		if ( !HasSnack || IsMenuOpen || IsBuilding || FoodStation.Active != null ) return;

		if ( Input.Down( "attack1" ) && _sinceEat > EatDelay )
		{
			_sinceEat = 0;
			_drunk += SnackInfo.Alcohol;
			RequestEat();
		}
		else if ( Input.Pressed( "attack2" ) && _sinceSnackDrawn > 0.4f )
		{
			RequestThrow( EyeRotation.Forward );
		}
	}

	/// <summary>A few beers make the world lean.</summary>
	private Rotation DrunkSway => _drunk < 0.05f
		? Rotation.Identity
		: Rotation.From( MathF.Sin( Time.Now * 0.9f ) * 3f * _drunk, MathF.Sin( Time.Now * 0.6f ) * 4f * _drunk, MathF.Sin( Time.Now * 0.75f ) * 9f * _drunk );

	[Rpc.Host]
	private void RequestEat()
	{
		if ( Rpc.Caller != Network.Owner || !HasSnack ) return;
		var kind = Snack;
		if ( --SnackLeft <= 0 ) Snack = SnackKind.None;
		EatEffects( kind );
	}

	[Rpc.Host]
	private void RequestThrow( Vector3 direction )
	{
		if ( Rpc.Caller != Network.Owner || !HasSnack || direction.IsNearZeroLength ) return;
		var kind = Snack;
		var info = SnackInfo;
		Snack = SnackKind.None;
		SnackLeft = 0;

		var forward = direction.Normal;
		var model = Model.Load( info.WorldModel );
		var go = new GameObject( true, $"Thrown {info.Name}" )
		{
			WorldPosition = EyePosition + forward * 24f - Vector3.Up * 6f,
			WorldRotation = Rotation.LookAt( forward ),
			WorldScale = info.WorldScale
		};
		go.Components.Create<ModelRenderer>().Model = model;
		go.Components.Create<ModelCollider>().Model = model;
		var body = go.Components.Create<Rigidbody>();
		var projectile = go.Components.Create<SnackProjectile>();
		projectile.Thrower = this;
		projectile.Kind = kind;
		if ( Networking.IsActive ) go.NetworkSpawn();

		body.Velocity = forward * 450f + Vector3.Up * 250f;
		body.AngularVelocity = forward + Vector3.Random * 15f;
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void EatEffects( SnackKind kind )
	{
		_sinceEat = 0;
		Sound.Play( SnackInfo.Get( kind ).EatSound, EyePosition );
		// A few crumbs fall off every bite.
		if ( SnackInfo.Get( kind ).Kernels )
			SnackProjectile.Kernels( EyePosition + EyeRotation.Forward * 14f - Vector3.Up * 5f, EyeRotation.Forward * 15f, 4, 25f );
	}

	/// <summary>Shows the snack in the hand for others, and in front of the camera for ourselves.</summary>
	private void UpdateSnackModels()
	{
		var firstPerson = !IsProxy && !ThirdPersonCamera;

		if ( !HasSnack || _snackShown != Snack )
		{
			if ( _snackWorld.IsValid() && Animator.IsValid() )
				Animator.HoldType = CitizenAnimationHelper.HoldTypes.None;
			_snackView?.Destroy();
			_snackWorld?.Destroy();
			_snackView = _snackWorld = null;
			_sinceSnackDrawn = 0;
			_snackShown = Snack;
			if ( !HasSnack ) return;
		}

		var info = SnackInfo;
		if ( Animator.IsValid() )
			Animator.HoldType = CitizenAnimationHelper.HoldTypes.HoldItem;

		if ( !_snackWorld.IsValid() )
		{
			_snackWorld = new GameObject( true, "Snack (hand)" ) { Parent = GameObject, NetworkMode = NetworkMode.Never, WorldScale = info.WorldScale };
			_snackWorld.Components.Create<ModelRenderer>().Model = Model.Load( info.WorldModel );
		}
		_snackWorld.Enabled = !firstPerson;
		if ( Body.IsValid() && Body.TryGetBoneTransform( "hold_R", out var hand ) )
		{
			_snackWorld.WorldPosition = hand.Position - Vector3.Up * 4f + WorldRotation.Left * 3f;
			_snackWorld.WorldRotation = Rotation.FromYaw( WorldRotation.Yaw() );
		}

		if ( !firstPerson || !Camera.IsValid() )
		{
			_snackView?.Destroy();
			_snackView = null;
			return;
		}

		if ( !_snackView.IsValid() )
		{
			_snackView = new GameObject( true, "Snack (view)" ) { Parent = Camera.GameObject, NetworkMode = NetworkMode.Never };
			var renderer = _snackView.Components.Create<ModelRenderer>();
			renderer.Model = Model.Load( info.ViewModel );
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		}

		// Sway behind the mouse, bob with the steps, rise when drawn, come up to the mouth for a bite.
		var turned = EyeAngles - _lastEyes;
		_lastEyes = EyeAngles;
		var sway = new Vector3( 0, turned.yaw.NormalizeDegrees(), turned.pitch.NormalizeDegrees() ) * 0.25f;
		_snackSway = Vector3.Lerp( _snackSway, sway.Clamp( -1.5f, 1.5f ), Time.Delta * 8f );

		var speed = Controller.IsValid() && !IsSeated ? Controller.Velocity.WithZ( 0 ).Length / WalkSpeed : 0f;
		var bob = new Vector3( 0, MathF.Sin( Time.Now * 8f ) * 0.35f, MathF.Abs( MathF.Cos( Time.Now * 8f ) ) * 0.45f ) * speed.Clamp( 0f, 1.5f );
		var draw = Ease( _sinceSnackDrawn / 0.35f );
		var bite = MathF.Sin( MathF.PI * Ease( _sinceEat / 0.7f ) );

		_snackView.LocalPosition = info.ViewOffset + info.BiteOffset * bite + _snackSway + bob + Vector3.Down * (1f - draw) * 22f;
		_snackView.LocalRotation = Rotation.From( -bite * 8f, 0f, 0f );
	}

	private static float Ease( float t )
	{
		t = MathX.Clamp( t, 0f, 1f );
		return t * t * (3f - 2f * t);
	}
}
