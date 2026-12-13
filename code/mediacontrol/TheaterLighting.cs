using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// Dark-theater lighting: the room lights fade out while something plays, a projector at the back throws the live
/// picture through the haze as a visible beam, and the screen lights the room. A cinema screen is matte, so it never
/// throws its picture back at the walls: it glows like a big soft panel. That is done with a grid of wide lights on the
/// screen, each with the colour of its part of the picture. Visual only, runs on every client. Put it next to
/// <see cref="ProjectorScreen"/>; the room lights are the lights tagged <c>room_light</c> in its zone.
/// </summary>
public sealed class TheaterLighting : Component
{
	public const string RoomLightTag = "room_light";

	/// <summary>Brightness of room lights while a video plays (1 = unchanged).</summary>
	[Property, Range( 0, 1 )] public float PlayingRoomLight { get; set; } = 0.0f;
	[Property] public float FadeSpeed { get; set; } = 1.2f;

	/// <summary>Optional booth object at the back of the room. If empty it is placed <see cref="ProjectorDistance"/> in front of the screen.</summary>
	[Property] public GameObject Booth { get; set; }
	/// <summary>Distance from the screen to the booth (units), used when no <see cref="Booth"/> is set.</summary>
	[Property] public float ProjectorDistance { get; set; } = 1370f;
	/// <summary>Height of the booth above the screen centre.</summary>
	[Property] public float ProjectorHeight { get; set; } = 220f;
	/// <summary>Screen width in world units (16:9).</summary>
	[Property] public float ScreenWidth { get; set; } = 800f;
	[Property] public float BeamIntensity { get; set; } = 10f;
	/// <summary>How strongly the beam shows in the haze.</summary>
	[Property] public float BeamFog { get; set; } = 4f;

	/// <summary>Size of the light haze volume that makes the beam visible (0 = no haze).</summary>
	[Property] public Vector3 HazeSize { get; set; } = new Vector3( 1380, 1180, 500 );
	[Property] public float HazeStrength { get; set; } = 0.35f;

	/// <summary>How brightly the screen lights the room.</summary>
	[Property] public float GlowIntensity { get; set; } = 90f;
	[Property] public float GlowRadius { get; set; } = 2000f;
	/// <summary>Soft seat and player shadows from the screen. One shadow map per glow light.</summary>
	[Property] public bool GlowShadows { get; set; } = true;

	private ProjectorScreen _screen;
	private MediaController _controller;
	private readonly Dictionary<Light, float> _baseIntensity = new();
	private readonly SpotLight[] _glow = new SpotLight[ProjectorScreen.GlowColumns * ProjectorScreen.GlowRows];
	private SpotLight _beam;
	private float _dim = 1f;
	private float _level;

	protected override void OnStart()
	{
		_screen = Components.Get<ProjectorScreen>();
		_controller = Components.Get<MediaController>();

		var boothPos = Booth.IsValid() ? Booth.WorldPosition : WorldPosition + WorldRotation.Forward * ProjectorDistance + Vector3.Up * ProjectorHeight;
		var toScreen = WorldPosition - boothPos;

		// The picture fills only part of the cookie, so the cone is wider than the screen by the same amount.
		_beam = CreateSpot( "Projector Beam", boothPos, Rotation.LookAt( toScreen.Normal ) );
		_beam.ConeOuter = MathF.Atan( ScreenWidth * 0.5f / ProjectorScreen.BeamFill / toScreen.Length ).RadianToDegree();
		_beam.ConeInner = _beam.ConeOuter * 0.95f;
		_beam.Radius = toScreen.Length * 1.3f;
		_beam.Attenuation = 0.05f;
		_beam.Shadows = true;
		_beam.FogStrength = BeamFog;

		for ( var row = 0; row < ProjectorScreen.GlowRows; row++ )
		for ( var column = 0; column < ProjectorScreen.GlowColumns; column++ )
		{
			// The screen faces the audience, so the left of the picture is on the screen's own right.
			var right = (0.5f - (column + 0.5f) / ProjectorScreen.GlowColumns) * ScreenWidth;
			var up = (0.5f - (row + 0.5f) / ProjectorScreen.GlowRows) * ScreenWidth * 9f / 16f;
			var pos = WorldPosition + WorldRotation.Forward * 8f + WorldRotation.Left * -right + WorldRotation.Up * up;

			// An inner cone of 0 fades with the cosine of the angle, how a matte surface gives off light.
			// Not the full 90 degrees: a shadow map can't cover that and leaves stripes on the walls.
			var light = CreateSpot( "Screen Glow", pos, WorldRotation );
			light.ConeInner = 0;
			light.ConeOuter = 82;
			light.Radius = GlowRadius;
			light.Attenuation = 1f;
			light.Shadows = GlowShadows;
			light.ShadowHardness = 0;
			light.ShadowBias = 0.5f;
			// Barely any, or the haze in front of the screen washes out the picture.
			light.FogStrength = 0.1f;
			// No highlights: they would show up as a row of dots instead of one screen.
			light.Contribution = Light.LightContribution.Diffuse | Light.LightContribution.Transmissive;
			_glow[row * ProjectorScreen.GlowColumns + column] = light;
		}

		// Haze: a faint volumetric fog box over this room, only lights with fog enabled show it.
		if ( HazeSize.x > 0 )
		{
			if ( !Scene.GetAllComponents<VolumetricFogController>().Any() )
				CreateChild( "Volumetric Fog", Vector3.Zero, Rotation.Identity ).Components.Create<VolumetricFogController>();

			// Centred on the theater's zone if it has one, floors can step down below the entrance.
			var zone = Scene.GetAllComponents<CinemaZone>().FirstOrDefault( z => z.Controller == _controller );
			var center = zone.IsValid() ? zone.WorldPosition : ((boothPos + WorldPosition) * 0.5f).WithZ( HazeSize.z * 0.5f );
			var haze = CreateChild( "Theater Haze", center, Rotation.Identity ).Components.Create<VolumetricFogVolume>();
			haze.Bounds = BBox.FromPositionAndSize( Vector3.Zero, HazeSize );
			haze.Strength = HazeStrength;
			// Nearly even through the room, fading only at its edges.
			haze.FalloffExponent = 0.2f;
		}
	}

	/// <summary>Placed in world units: the screen object is scaled up, local offsets would be too.</summary>
	private GameObject CreateChild( string name, Vector3 position, Rotation rotation )
	{
		return new GameObject( true, name ) { Parent = GameObject, WorldPosition = position, WorldRotation = rotation, WorldScale = Vector3.One };
	}

	private SpotLight CreateSpot( string name, Vector3 position, Rotation rotation )
	{
		var light = CreateChild( name, position, rotation ).Components.Create<SpotLight>( false );
		light.FogMode = Light.FogInfluence.Enabled;
		return light;
	}

	/// <summary>With several theaters in a map, each one only dims the lights inside its own zones.</summary>
	private bool InThisTheater( Vector3 point )
	{
		var zones = Scene.GetAllComponents<CinemaZone>().Where( z => z.Controller == _controller );
		return !zones.Any() || zones.Any( z => z.Contains( point ) );
	}

	protected override void OnUpdate()
	{
		if ( !_controller.IsValid() || !_screen.IsValid() || _beam == null )
			return;

		var playing = _controller.Playing != null && _screen.HasPicture;

		// Remember what the room lights were authored at; they come and go with the scene.
		foreach ( var go in Scene.FindAllWithTag( RoomLightTag ) )
		{
			if ( !InThisTheater( go.WorldPosition ) ) continue;
			foreach ( var light in go.Components.GetAll<Light>() )
				_baseIntensity.TryAdd( light, light.Intensity );
		}

		var target = _controller.Playing != null ? PlayingRoomLight : 1f;
		_dim = _dim.LerpTo( target, Time.Delta * FadeSpeed );

		foreach ( var (light, baseIntensity) in _baseIntensity )
		{
			if ( light.IsValid() )
				light.Intensity = baseIntensity * _dim;
		}

		// Fade in with the picture, and go dark quickly when the video stops.
		_level = _level.LerpTo( playing ? 1f : 0f, Time.Delta * (playing ? 3f : 10f) );
		var on = _level > 0.01f && _screen.BeamTexture.IsValid();

		_beam.Enabled = on;
		_beam.Cookie = _screen.BeamTexture;
		_beam.LightColor = Color.White;
		_beam.Intensity = BeamIntensity * _level;

		for ( var i = 0; i < _glow.Length; i++ )
		{
			_glow[i].Enabled = on;
			_glow[i].LightColor = _screen.GlowColor( i % ProjectorScreen.GlowColumns, i / ProjectorScreen.GlowColumns );
			_glow[i].Intensity = GlowIntensity / _glow.Length * _level;
		}
	}
}
