using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.Utility;

namespace Cinema;

/// <summary>
/// The top of a cloud layer, seen from above, for buildings to stand in. One mesh made when the map loads,
/// so it costs one draw call and nothing in the scene file. Looks only, people fall through it.
/// </summary>
public sealed class CloudSea : Component, Component.ExecuteInEditor
{
	/// <summary>Width and depth in units.</summary>
	[Property] public float Extent { get; set; } = 36000f;
	[Property, Range( 32, 320 )] public int Cells { get; set; } = 120;
	/// <summary>From the deepest valley to the highest top.</summary>
	[Property] public float Height { get; set; } = 300f;
	/// <summary>Size of one big billow.</summary>
	[Property] public float Billow { get; set; } = 3000f;
	/// <summary>Size of one repeat of the painted clouds.</summary>
	[Property] public float TextureSize { get; set; } = 13000f;
	[Property] public Material Surface { get; set; }
	[Property] public Color Tint { get; set; } = Color.White;

	private GameObject _looks;

	protected override void OnEnabled() => Build();
	protected override void OnDisabled() => _looks?.Destroy();

	/// <summary>Gentle swells. The cloud itself is painted on, with the moonlight in it.</summary>
	private float HeightAt( float x, float y ) => (Noise.Perlin( x * 100f / Billow, y * 100f / Billow ) - 0.5f) * Height;

	private void Build()
	{
		_looks?.Destroy();
		if ( Surface == null ) return;

		var side = Cells + 1;
		var step = Extent / Cells;
		var heights = new float[side * side];
		for ( var y = 0; y < side; y++ )
		for ( var x = 0; x < side; x++ )
			heights[y * side + x] = HeightAt( x * step, y * step );

		float At( int x, int y ) => heights[Math.Clamp( y, 0, Cells ) * side + Math.Clamp( x, 0, Cells )];

		var vertices = new List<SimpleVertex>( side * side );
		for ( var y = 0; y < side; y++ )
		for ( var x = 0; x < side; x++ )
		{
			var normal = new Vector3( At( x - 1, y ) - At( x + 1, y ), At( x, y - 1 ) - At( x, y + 1 ), step * 2f ).Normal;
			vertices.Add( new SimpleVertex( new Vector3( x * step - Extent / 2f, y * step - Extent / 2f, At( x, y ) ), normal, Vector3.Forward, new Vector2( x, y ) * step / TextureSize ) );
		}

		var indices = new List<int>( Cells * Cells * 6 );
		for ( var y = 0; y < Cells; y++ )
		for ( var x = 0; x < Cells; x++ )
		{
			var a = y * side + x;
			indices.AddRange( new[] { a, a + 1, a + side, a + 1, a + side + 1, a + side } );
		}

		var mesh = new Mesh( Surface );
		mesh.CreateVertexBuffer( vertices.Count, SimpleVertex.Layout, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		mesh.Bounds = BBox.FromPositionAndSize( Vector3.Zero, new Vector3( Extent, Extent, Height * 4f ) );

		_looks = new GameObject( true, "Cloud Top" ) { Parent = GameObject, Flags = GameObjectFlags.NotSaved, NetworkMode = NetworkMode.Never };
		var renderer = _looks.Components.Create<ModelRenderer>();
		renderer.Model = Model.Builder.AddMesh( mesh ).Create();
		renderer.Tint = Tint;
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
	}
}
