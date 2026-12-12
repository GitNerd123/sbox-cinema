using System.Collections.Generic;
using Sandbox;

namespace Cinema;

/// <summary>
/// The projector look: room lights fade down while something plays and the screen throws its own light into the
/// room, tinted by the picture (a spot light with the live picture as cookie plus a few soft colour lights).
/// Visual only, runs on every client. Put it next to <see cref="ProjectorScreen"/>; the room lights are the
/// lights tagged <c>room_light</c>.
/// </summary>
public sealed class TheaterLighting : Component
{
	public const string RoomLightTag = "room_light";

	/// <summary>Brightness of room lights while a video plays (1 = unchanged).</summary>
	[Property, Range( 0, 1 )] public float PlayingRoomLight { get; set; } = 0.03f;
	[Property] public float FadeSpeed { get; set; } = 1.2f;
	/// <summary>Strength of the colour spill. Kept modest so bright scenes do not blow out the room.</summary>
	[Property] public float SpillIntensity { get; set; } = 9f;
	[Property] public float SpillRadius { get; set; } = 1500f;

	private ProjectorScreen _screen;
	private MediaController _controller;
	private readonly Dictionary<Light, float> _baseIntensity = new();
	private readonly List<PointLight> _spill = new();
	private SpotLight _projector;
	private float _dim = 1f;

	protected override void OnStart()
	{
		_screen = Components.Get<ProjectorScreen>();
		_controller = Components.Get<MediaController>();

		// The screen faces into the room along its forward axis.
		_projector = CreateLight<SpotLight>( "Screen Projector Light", new Vector3( 30, 0, 0 ) );
		_projector.ConeOuter = 75;
		_projector.ConeInner = 55;
		_projector.Radius = SpillRadius * 1.5f;
		_projector.Shadows = false;
		_projector.Enabled = false;

		foreach ( var offset in new[] { new Vector3( 120, 0, 0 ), new Vector3( 90, -380, 0 ), new Vector3( 90, 380, 0 ) } )
		{
			var l = CreateLight<PointLight>( "Screen Spill", offset );
			l.Radius = SpillRadius;
			l.Shadows = false;
			l.Attenuation = 1.2f;
			l.Enabled = false;
			_spill.Add( l );
		}
	}

	private T CreateLight<T>( string name, Vector3 localPos ) where T : Light, new()
	{
		var go = new GameObject( true, name ) { Parent = GameObject, LocalPosition = localPos, LocalRotation = Rotation.Identity };
		return go.Components.Create<T>();
	}

	protected override void OnUpdate()
	{
		if ( !_controller.IsValid() || !_screen.IsValid() || _projector == null )
			return;

		var playing = _controller.Playing != null && _screen.HasPicture;

		// Remember what the room lights were authored at; they come and go with the scene.
		foreach ( var go in Scene.FindAllWithTag( RoomLightTag ) )
		{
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

		var color = _screen.AverageColor;
		var luma = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;

		// Do not blow out: bright frames are scaled down, dark ones are lifted a little.
		var gain = SpillIntensity / MathX.Clamp( luma * 2f, 0.5f, 1.5f );
		var tint = new Color( color.r, color.g, color.b, 1f );

		_projector.Enabled = playing;
		_projector.Cookie = _screen.FrameTexture;
		_projector.LightColor = Color.White;
		_projector.Intensity = SpillIntensity * 1.5f;

		foreach ( var l in _spill )
		{
			l.Enabled = playing;
			l.LightColor = tint;
			l.Intensity = gain * 0.8f;
		}
	}
}
