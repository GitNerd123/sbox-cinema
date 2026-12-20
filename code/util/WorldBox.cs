using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>A box whose texture keeps its real size however long the box is.</summary>
public static class WorldBox
{
	public static void Create( GameObject go, Vector3 size, string material, Color tint, float textureSize = 96f )
	{
		var half = size / 2f;
		var mesh = new PolygonMesh();
		var surface = Material.Load( material );

		void Face( Vector3 normal, Vector3 right, Vector3 up )
		{
			var corners = new[] { normal + right - up, normal + right + up, normal - right + up, normal - right - up }.Select( c => c * half ).ToArray();
			var face = mesh.AddFace( mesh.AddVertices( corners ) );
			mesh.SetFaceMaterial( face, surface );
			mesh.SetFaceTextureCoords( face, corners.Select( c => new Vector2(
				Vector3.Dot( c, right ) / textureSize,
				// Walls start counting at the top, where panels have their moulding.
				(up.z > 0.5f ? half.z - c.z : -Vector3.Dot( c, up )) / textureSize ) ).ToArray() );
		}

		Face( new( 1, 0, 0 ), new( 0, 1, 0 ), new( 0, 0, 1 ) );
		Face( new( -1, 0, 0 ), new( 0, -1, 0 ), new( 0, 0, 1 ) );
		Face( new( 0, 1, 0 ), new( -1, 0, 0 ), new( 0, 0, 1 ) );
		Face( new( 0, -1, 0 ), new( 1, 0, 0 ), new( 0, 0, 1 ) );
		Face( new( 0, 0, 1 ), new( 0, -1, 0 ), new( 1, 0, 0 ) );
		Face( new( 0, 0, -1 ), new( 0, 1, 0 ), new( 1, 0, 0 ) );

		var component = go.Components.Create<MeshComponent>();
		component.Mesh = mesh;
		component.Color = tint;
		component.Collision = MeshComponent.CollisionType.None;
	}
}
