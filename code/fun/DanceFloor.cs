using System;
using System.Collections.Generic;
using Sandbox;

namespace Cinema;

/// <summary>
/// Light-up floor: tiles run colour patterns and flash white under your feet, with moving party lights above.
/// Purely visual, each client runs its own from the clock.
/// </summary>
public sealed class DanceFloor : Component
{
	[Property] public int Columns { get; set; } = 6;
	[Property] public int Rows { get; set; } = 6;
	[Property] public float TileSize { get; set; } = 40f;
	[Property] public float Brightness { get; set; } = 0.9f;
	[Property] public float BeatsPerMinute { get; set; } = 118f;
	/// <summary>Height of the party lights above the floor.</summary>
	[Property] public float LightHeight { get; set; } = 165f;
	[Property] public float LightIntensity { get; set; } = 14f;
	/// <summary>Optional, spins above the floor.</summary>
	[Property] public GameObject Ball { get; set; }

	private readonly List<ModelRenderer> _tiles = new();
	private readonly List<SpotLight> _lights = new();
	private PointLight _glow;

	protected override void OnStart()
	{
		var box = Model.Load( "models/dev/box.vmdl" ); // 50 unit cube
		var glow = Material.Load( "materials/glow_tint.vmat" );
		for ( var y = 0; y < Rows; y++ )
		for ( var x = 0; x < Columns; x++ )
		{
			var tile = new GameObject( true, "Tile" ) { Parent = GameObject, NetworkMode = NetworkMode.Never };
			tile.LocalPosition = new Vector3( (x - (Columns - 1) / 2f) * TileSize, (y - (Rows - 1) / 2f) * TileSize, 0.6f );
			tile.LocalScale = new Vector3( (TileSize - 2f) / 50f, (TileSize - 2f) / 50f, 1.2f / 50f );
			var renderer = tile.Components.Create<ModelRenderer>();
			renderer.Model = box;
			renderer.MaterialOverride = glow;
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
			_tiles.Add( renderer );
		}

		for ( var i = 0; i < 4; i++ )
		{
			var go = new GameObject( true, "Party Light" ) { Parent = GameObject, NetworkMode = NetworkMode.Never };
			go.LocalPosition = new Vector3( (i % 2 == 0 ? -1 : 1) * Columns * TileSize * 0.35f, (i < 2 ? -1 : 1) * Rows * TileSize * 0.35f, LightHeight );
			var light = go.Components.Create<SpotLight>();
			light.ConeOuter = 26;
			light.ConeInner = 12;
			light.Radius = LightHeight * 3f;
			light.Attenuation = 0.6f;
			light.Shadows = false;
			_lights.Add( light );
		}

		var glowObject = new GameObject( true, "Floor Glow" ) { Parent = GameObject, LocalPosition = Vector3.Up * 24f, NetworkMode = NetworkMode.Never };
		_glow = glowObject.Components.Create<PointLight>();
		_glow.Radius = TileSize * Columns * 1.1f;
		_glow.Shadows = false;
	}

	protected override void OnUpdate()
	{
		// Nobody near: don't spend time on it.
		var viewer = Scene.Camera;
		if ( viewer.IsValid() && viewer.WorldPosition.Distance( WorldPosition ) > 1100f ) return;

		var beat = Time.Now * BeatsPerMinute / 60f;
		var pattern = (int)(beat / 16f) % 3;
		var pulse = 0.55f + 0.45f * MathF.Pow( 1f - beat % 1f, 2f );

		for ( var i = 0; i < _tiles.Count; i++ )
		{
			int x = i % Columns, y = i / Columns;
			var hue = pattern switch
			{
				0 => (x + y) * 24f + MathF.Floor( beat ) * 48f,
				1 => new Vector2( x - (Columns - 1) / 2f, y - (Rows - 1) / 2f ).Length * 55f - beat * 60f,
				_ => ((x * 7 + y * 13 + (int)beat * 5) % 12) * 30f
			};
			var colour = new ColorHsv( ((hue % 360f) + 360f) % 360f, 0.9f, 1f ).ToColor();
			var on = pattern == 0 && (x + y + (int)beat) % 2 == 0 ? 0.35f : 1f;
			_tiles[i].Tint = (colour * (Brightness * pulse * on)).WithAlpha( 1f );
		}

		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			var local = WorldTransform.PointToLocal( player.WorldPosition );
			if ( local.z < -10f || local.z > 60f ) continue;
			var x = (int)MathF.Floor( local.x / TileSize + Columns / 2f );
			var y = (int)MathF.Floor( local.y / TileSize + Rows / 2f );
			if ( x >= 0 && y >= 0 && x < Columns && y < Rows ) _tiles[y * Columns + x].Tint = Color.White * 1.6f;
		}

		for ( var i = 0; i < _lights.Count; i++ )
		{
			var t = Time.Now * (0.7f + i * 0.13f) + i * 1.7f;
			_lights[i].WorldRotation = WorldRotation * Rotation.From( 90f - 32f * MathF.Sin( t ), t * 57f, 0f );
			_lights[i].LightColor = new ColorHsv( (Time.Now * 40f + i * 90f) % 360f, 0.85f, 1f ).ToColor();
			_lights[i].Intensity = LightIntensity * pulse;
		}
		_glow.LightColor = new ColorHsv( (MathF.Floor( beat ) * 48f) % 360f, 0.7f, 1f ).ToColor();
		_glow.Intensity = LightIntensity * 0.25f * pulse;

		if ( Ball.IsValid() ) Ball.WorldRotation = Rotation.FromYaw( Time.Now * 25f );
	}
}
