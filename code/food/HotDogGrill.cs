using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// Cook a hot dog by rolling it. The sausage has eight sides and only the one against the hot plate cooks:
/// roll too slowly and it burns there, take it off too early and the rest is raw.
/// </summary>
public sealed class HotDogGrill : FoodStation
{
	public const int Sides = 8;
	public const float Raw = 0.65f;
	public const float Burnt = 1.3f;

	/// <summary>Where the middle sausage lies, in the groove between two rollers. They roll around this object's Y axis.</summary>
	[Property] public Vector3 PlateOffset { get; set; } = new( 1.45f, 0, 16.5f );
	/// <summary>Sausages on the rollers. The rollers turn them all together, so they cook the same.</summary>
	[Property] public int Sausages { get; set; } = 5;
	/// <summary>Distance between sausages, two rollers apart.</summary>
	[Property] public float Spacing { get; set; } = 5.78f;
	/// <summary>Doneness per second on the side facing the plate.</summary>
	[Property] public float Heat { get; set; } = 0.42f;
	[Property] public float RollSpeed { get; set; } = 200f;
	[Property] public float SausageScale { get; set; } = 1f;

	/// <summary>Doneness of each side, one character per side (0..2 in steps of 0.04).</summary>
	[Sync( SyncFlags.FromHost )] private string Packed { get; set; } = "";
	[Sync( SyncFlags.FromHost )] private float HostAngle { get; set; }

	private readonly float[] _done = new float[Sides];
	private float _angle;
	private TimeSince _sinceSent;
	private TimeSince _sincePacked;
	private TimeSince _sinceSmoke;
	private GameObject _batch;
	private readonly List<ModelRenderer> _parts = new();
	private SoundHandle _sizzle;

	public override string Title => "Hot dog";
	public override string Hint => "Hold left / right click to roll it. Brown every side, don't let one burn. E to take it off.";
	protected override string StartText => "grill a hot dog";
	protected override string TakeText => "take the hot dog";

	/// <summary>0 = raw, 1 = golden, above <see cref="Burnt"/> = charcoal.</summary>
	public float Doneness( int side ) => side < Packed.Length ? (Packed[side] - 'A') * 0.04f : 0f;

	/// <summary>The side on the plate right now.</summary>
	public int HotSide => ((int)MathF.Round( -_angle / (360f / Sides) ) % Sides + Sides) % Sides;

	public static Color Colour( float done )
	{
		var raw = new Color( 0.72f, 0.27f, 0.21f );
		var golden = new Color( 0.27f, 0.06f, 0.015f );
		var black = new Color( 0.03f, 0.025f, 0.02f );
		return done < 1f ? Color.Lerp( raw, golden, done ) : Color.Lerp( golden, black, (done - 1f) / 0.45f );
	}

	protected override void Begin()
	{
		Array.Clear( _done );
		HostAngle = 0;
		Pack();
	}

	protected override void Finish( Player player )
	{
		var worst = _done.Max();
		var least = _done.Min();
		if ( worst >= Burnt && _done.Count( d => d >= Burnt ) >= 3 )
			Give( player, SnackKind.HotDog, 1, "Charcoal. You burnt it!", 0, "sounds/cook/cough.sound" );
		else if ( worst >= Burnt )
			Give( player, SnackKind.HotDog, 3, "A bit burnt on one side", 0, "sounds/snack/splat.sound" );
		else if ( least < 0.3f )
			Give( player, SnackKind.HotDog, 1, "Still raw inside. Yuck!", 0, "sounds/snack/splat.sound" );
		else if ( least < Raw )
			Give( player, SnackKind.HotDog, 4, "Nearly done. Not bad", 0, "sounds/snack/servicebell.sound" );
		else
			Give( player, SnackKind.HotDog, 5, "PERFECT hot dog!", 15, "sounds/fun/score.sound" );
	}

	protected override void OnUpdate()
	{
		if ( IsMine )
		{
			var roll = (Input.Down( "attack1" ) ? 1f : 0f) - (Input.Down( "attack2" ) ? 1f : 0f);
			_angle += roll * RollSpeed * Time.Delta;
			if ( _sinceSent > 0.08f )
			{
				_sinceSent = 0;
				SendAngle( _angle );
			}
		}
		else
		{
			_angle = MathX.Lerp( _angle, HostAngle, Time.Delta * 12f );
		}

		if ( !IsProxy || !Networking.IsActive || Networking.IsHost ) Cook();
		Show();
	}

	[Rpc.Host( NetFlags.Unreliable )]
	private void SendAngle( float angle )
	{
		if ( IsBusy && float.IsFinite( angle ) ) HostAngle = angle;
	}

	/// <summary>Host only.</summary>
	private void Cook()
	{
		if ( !IsBusy ) return;

		for ( var i = 0; i < Sides; i++ )
		{
			// How much this side faces down. Its neighbours get a little too, the top nothing.
			var facing = MathF.Cos( (HostAngle + i * 360f / Sides).DegreeToRadian() );
			var contact = MathF.Pow( MathF.Max( 0f, facing ), 3f );
			_done[i] = MathF.Min( 2f, _done[i] + contact * Heat * Time.Delta );
		}
		if ( _sincePacked > 0.1f ) Pack();
	}

	private void Pack()
	{
		_sincePacked = 0;
		Packed = new string( _done.Select( d => (char)('A' + (int)MathF.Round( d / 0.04f )) ).ToArray() );
	}

	private void Show()
	{
		Loop( ref _sizzle, "sounds/cook/sizzle.sound", WorldPosition + Vector3.Up * 20f, IsBusy ? 0.35f + 0.65f * MathX.Clamp( Doneness( HotSide ), 0f, 1f ) : 0f );

		if ( !IsBusy )
		{
			_batch?.Destroy();
			_batch = null;
			_angle = 0;
			return;
		}

		if ( !_batch.IsValid() ) Build();

		foreach ( var sausage in _batch.Children ) sausage.LocalRotation = Rotation.From( _angle, 0f, 0f );
		for ( var i = 0; i < _parts.Count; i++ ) _parts[i].Tint = Colour( Doneness( i % Sides ) );

		if ( Doneness( HotSide ) > 1.1f && _sinceSmoke > 0.12f )
		{
			_sinceSmoke = 0;
			Smoke( Random.Shared.FromList( _batch.Children ).WorldPosition + Vector3.Up * 2f, Doneness( HotSide ) > Burnt ? 0.5f : 0.25f );
		}
	}

	/// <summary>Each sausage is eight lengthwise strips of skin, so every side can have its own colour.</summary>
	private void Build()
	{
		_parts.Clear();
		_batch = new GameObject( true, "Sausages" ) { Parent = GameObject, LocalPosition = PlateOffset, NetworkMode = NetworkMode.Never };
		_strip ??= BuildStrip();
		for ( var n = 0; n < Sausages; n++ )
		{
			var sausage = new GameObject( true, "Sausage" ) { Parent = _batch, LocalPosition = Vector3.Forward * (n - (Sausages - 1) / 2f) * Spacing, LocalScale = SausageScale };
			for ( var i = 0; i < Sides; i++ )
			{
				var part = new GameObject( true, "Side" ) { Parent = sausage, LocalRotation = Rotation.From( i * 360f / Sides, 0f, 0f ) };
				var renderer = part.Components.Create<ModelRenderer>();
				renderer.Model = _strip;
				_parts.Add( renderer );
			}
		}
	}

	private static Model _strip;

	/// <summary>One eighth of a capsule's skin, facing down, lying along Y.</summary>
	private static Model BuildStrip()
	{
		const float radius = 1.45f, half = 8.5f; // half the length, round ends included
		const int cap = 6, across = 4;
		var vertices = new List<SimpleVertex>();
		var indices = new List<int>();

		for ( var ring = 0; ring < (cap + 1) * 2; ring++ )
		{
			var end = ring <= cap ? -1f : 1f;
			var lift = (ring <= cap ? ring : cap * 2 + 1 - ring) / (float)cap * MathF.PI / 2f; // 0 at the tip
			var along = end * (half - radius + radius * MathF.Cos( lift ));
			for ( var k = 0; k <= across; k++ )
			{
				var around = Rotation.From( (k / (float)across - 0.5f) * 360f / Sides, 0f, 0f ) * Vector3.Down;
				var normal = around * MathF.Sin( lift ) + Vector3.Left * end * MathF.Cos( lift );
				vertices.Add( new SimpleVertex( around * radius * MathF.Sin( lift ) + Vector3.Left * along, normal, Vector3.Left, new Vector2( k / (float)across, along / 4f ) ) );
			}
		}
		for ( var ring = 0; ring < (cap + 1) * 2 - 1; ring++ )
		for ( var k = 0; k < across; k++ )
		{
			var a = ring * (across + 1) + k;
			var b = a + across + 1;
			foreach ( var (x, y, z) in new[] { (a, b, a + 1), (a + 1, b, b + 1) } )
			{
				// Wind every triangle so that it faces outwards.
				var face = Vector3.Cross( vertices[y].position - vertices[x].position, vertices[z].position - vertices[x].position );
				var outwards = Vector3.Dot( face, vertices[x].normal + vertices[y].normal + vertices[z].normal ) > 0f;
				indices.Add( x );
				indices.Add( outwards ? y : z );
				indices.Add( outwards ? z : y );
			}
		}

		var mesh = new Mesh( Material.Load( "materials/food_tint.vmat" ) );
		mesh.CreateVertexBuffer( vertices.Count, SimpleVertex.Layout, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		mesh.Bounds = new BBox( new Vector3( -radius, -half, -radius ), new Vector3( radius, half, radius ) );
		return Model.Builder.AddMesh( mesh ).Create();
	}

	private static void Smoke( Vector3 position, float alpha )
	{
		var go = new GameObject( true, "Smoke" ) { WorldPosition = position, NetworkMode = NetworkMode.Never };
		var effect = go.Components.Create<ParticleEffect>();
		effect.MaxParticles = 2;
		effect.Lifetime = 1.6f;
		effect.ApplyShape = true;
		effect.Scale = new ParticleFloat( 3f, 6f );
		effect.ApplyColor = true;
		effect.ApplyAlpha = true;
		effect.Alpha = alpha * 0.5f;
		effect.Tint = new Color( 0.5f, 0.5f, 0.5f );
		effect.InitialVelocity = new ParticleVector3 { X = 0, Y = 0, Z = 22f };
		effect.StartVelocity = new ParticleFloat( 1f, 5f );
		var renderer = go.Components.Create<ParticleSpriteRenderer>();
		renderer.Texture = Texture.Load( "materials/soft_puff.png" );
		var emitter = go.Components.Create<ParticleSphereEmitter>();
		emitter.Radius = 1f;
		emitter.Burst = 1;
		emitter.Rate = 0;
		emitter.Loop = false;
		emitter.DestroyOnEnd = false;
		go.Components.Create<SnackLitter>().Seconds = 2f;
	}

	protected override void OnDisabled() => Loop( ref _sizzle, null, default, 0f );
}
