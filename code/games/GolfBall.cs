using System;
using Sandbox;

namespace Cinema;

/// <summary>Minigolf: look where you want to go, hold left click, let go at the right power.</summary>
public sealed class GolfBall : GameBall
{
	public const float BallRadius = 5f;
	public const int MaxStrokes = 10;

	[Property] public float MaxPower { get; set; } = 900f;

	public override float Radius => BallRadius;
	public override bool HidesRider => true;
	protected override float CameraDistance => 150f;

	public int Hole { get; private set; }
	public int Strokes { get; private set; }
	public int Total { get; private set; }
	/// <summary>0..1 while holding the button.</summary>
	public float Power { get; private set; }
	public bool IsReady { get; private set; }

	private GolfCourse Golf => Course as GolfCourse;
	public GolfHole CurrentHole => Golf.IsValid() && Hole < Golf.Holes.Count ? Golf.Holes[Hole] : null;

	private TimeSince _sinceMoving = 0;
	private TimeSince _sinceHoled = 100;
	private bool _holed;
	private float _held;
	private Vector3 _lastSpot;
	private GameObject _arrow;

	protected override void BuildLooks()
	{
		AddSphere( GameObject, Radius, "materials/food_tint.vmat", Color.White, Vector3.One );
		AddSphere( GameObject, Radius * 1.02f, "materials/glow_tint.vmat", (RiderColour * 0.5f).WithAlpha( 1f ), new Vector3( 1f, 1f, 0.2f ) );
	}

	protected override void Begin() => StartHole( 0 );

	private void StartHole( int hole )
	{
		Hole = hole;
		Strokes = 0;
		_holed = false;
		_held = Power = 0;
		_lastSpot = CurrentHole.Tee.WorldPosition + Vector3.Up * (Radius + 1f) + CurrentHole.Tee.WorldRotation.Right * Game.Random.Float( -25f, 25f );
		PutAt( _lastSpot );
		if ( Player.Local.IsValid() ) Player.Local.EyeAngles = new Angles( 22, CurrentHole.Tee.WorldRotation.Yaw(), 0 );
		Say( $"Hole {hole + 1}, par {CurrentHole.Par}" );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsMine || CurrentHole == null || !Player.Local.IsValid() ) return;

		var holding = IsReady && !Player.Local.IsMenuOpen && Input.Down( "attack1" ) && !Input.Pressed( "attack2" );
		if ( Input.Pressed( "attack2" ) ) _held = -100f; // changed my mind
		if ( holding )
		{
			_held += Time.Delta;
			// Up and down again, so letting go takes a bit of timing.
			var swing = MathF.Max( 0f, _held ) / 1.1f % 2f;
			Power = swing < 1f ? swing : 2f - swing;
		}
		else
		{
			if ( _held > 0.05f && IsReady ) Hit();
			_held = Power = 0;
		}
		ShowArrow();
	}

	private void Hit()
	{
		var direction = Rotation.FromYaw( Player.Local.EyeAngles.yaw ).Forward;
		_lastSpot = WorldPosition;
		Body.Velocity = direction * MathF.Max( 0.04f, Power ) * MaxPower;
		Strokes++;
		IsReady = false;
		_sinceMoving = 0;
		Sound.Play( "sounds/fun/putt.sound", WorldPosition );
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsMine || CurrentHole == null ) return;

		if ( _holed )
		{
			if ( _sinceHoled > 1.6f ) NextHole();
			return;
		}

		var velocity = Body.Velocity;
		if ( velocity.Length > 5f ) _sinceMoving = 0;
		// The grass slows a rolling ball until it lies still.
		if ( !IsReady && MathF.Abs( velocity.z ) < 12f ) Body.Velocity = velocity.WithZ( 0 ).Normal * MathF.Max( 0f, velocity.WithZ( 0 ).Length - 45f * Time.Delta ) + Vector3.Up * velocity.z;
		IsReady = _sinceMoving > 0.35f;

		var cup = CurrentHole.Cup.WorldPosition - WorldPosition;
		if ( cup.WithZ( 0 ).Length < 11f && MathF.Abs( cup.z ) < 14f && velocity.Length < 430f )
		{
			Holed();
			return;
		}

		if ( WorldPosition.z < CurrentHole.WorldPosition.z - CurrentHole.FallDepth )
		{
			PutAt( _lastSpot );
			Strokes++;
			Say( "Out of bounds, one extra stroke" );
		}
		if ( Strokes >= MaxStrokes && IsReady )
		{
			Say( "That's enough. Next!" );
			Finish();
		}
	}

	private void Holed()
	{
		var under = CurrentHole.Par - Strokes;
		Say( Strokes == 1 ? "HOLE IN ONE!" : under >= 2 ? "EAGLE!" : under == 1 ? "BIRDIE!" : under == 0 ? "Par" : $"{-under} over par" );
		Sound.Play( "sounds/fun/score.sound", WorldPosition );
		PutAt( CurrentHole.Cup.WorldPosition + Vector3.Up * Radius );
		Finish();
	}

	private void Finish()
	{
		_holed = true;
		_sinceHoled = 0;
		IsReady = false;
		Total += Strokes;
	}

	private void NextHole()
	{
		if ( Hole + 1 < Golf.Holes.Count )
		{
			StartHole( Hole + 1 );
			return;
		}
		_sinceHoled = -1000; // once
		Golf.RequestFinish( Total, 0 );
	}

	/// <summary>A line on the ground where the ball will go, longer with more power.</summary>
	private void ShowArrow()
	{
		if ( !_arrow.IsValid() )
		{
			_arrow = new GameObject( true, "Aim" ) { NetworkMode = NetworkMode.Never };
			var renderer = _arrow.Components.Create<ModelRenderer>();
			renderer.Model = Model.Load( "models/dev/box.vmdl" ); // 50 unit cube
			renderer.MaterialOverride = Material.Load( "materials/glow_tint.vmat" );
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		}
		_arrow.Enabled = IsReady;
		if ( !IsReady ) return;
		var rotation = Rotation.FromYaw( Player.Local.EyeAngles.yaw );
		var length = 30f + Power * 110f;
		_arrow.WorldPosition = WorldPosition + rotation.Forward * (Radius + 3f + length / 2f) + Vector3.Down * (Radius - 1f);
		_arrow.WorldRotation = rotation;
		_arrow.WorldScale = new Vector3( length, 2.2f, 0.4f ) / 50f;
		_arrow.Components.Get<ModelRenderer>().Tint = Color.Lerp( new Color( 0.3f, 0.6f, 0.35f ), new Color( 0.9f, 0.12f, 0.05f ), Power );
	}

	protected override void OnDestroy() => _arrow?.Destroy();
}
