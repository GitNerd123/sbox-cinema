// rain_glass: a standalone module, the whole shader for Borealis.Vulkan (docs/reference/borealis-standalone-modules.md).
//=========================================================================================
// Rain Glass (low-poly)
// Refractive window glass with rain drops (realistic or low-poly) that bead, slide down in stick-slip
// jumps and wipe clear trails through fogged-up glass. Inspired by CS2 / "Heartfelt".
//
// Put on a plane that covers the window pane. Any rotation works - drops always run downhill along the glass.
//=========================================================================================

// HEADER: Description = "Low-poly rain on glass: refraction, faceted sliding drops, fogged glass";

#include "sbox/pass.slangh"

Mode( Forward );
Mode( ToolsShadingComplexity, "tools_shading_complexity.shader" );
#include "common/features.hlsl"

#include "common/shared.hlsl"

struct VertexInput
{
	#include "common/vertexinput.hlsl"
};

struct PixelInput
{
	#include "common/pixelinput.hlsl"
};

#if ( PROGRAM == VFX_PROGRAM_VS )
#include "common/vertex.hlsl"

[shader( "vertex" )] PixelInput MainVs( VertexInput i )
{
	PixelInput o = ProcessVertex( i );
	return FinalizeVertex( o );
}

#endif // VS

#if ( PROGRAM == VFX_PROGRAM_PS )
// Same setup as s&box's built-in glass.shader: we composite the refracted scene ourselves, so no blending
#define DEPTH_STATE_ALREADY_SET 1
#define BLEND_MODE_ALREADY_SET 1
#define S_TRANSLUCENT 1

#include "common/pixel.hlsl"

BoolAttribute( bWantsFBCopyTexture, true );
Texture2D g_tFrameBufferCopyTexture < Attribute( "FrameBufferCopyTexture" ); SrgbRead( false ); >;

// ---- Rain ----
float g_flRainAmount   < UiType( Slider ); Default( 0.75 ); Range( 0.0, 1.0 );  UiGroup( "Rain,10/10" ); >;
float g_flDropScale    < UiType( Slider ); Default( 24.0 ); Range( 2.0, 200.0 ); UiGroup( "Rain,10/20" ); >;
float g_flSlideSpeed   < UiType( Slider ); Default( 0.25 ); Range( 0.0, 2.0 );  UiGroup( "Rain,10/30" ); >;
float g_flDropAngle    < UiType( Slider ); Default( 0.0 );  Range( -80.0, 80.0 ); UiGroup( "Rain,10/35" ); >;
float g_flStaticDrops  < UiType( Slider ); Default( 0.6 );  Range( 0.0, 1.0 );  UiGroup( "Rain,10/40" ); >;

// ---- Style ----
float g_flRealism      < UiType( Slider ); Default( 1.0 );  Range( 0.0, 1.0 );  UiGroup( "Style,5/10" ); >;   // 0 = low-poly gems, 1 = real round water
float g_flMicroDrops   < UiType( Slider ); Default( 0.6 );  Range( 0.0, 1.0 );  UiGroup( "Style,5/20" ); >;
float g_flFogPatchiness< UiType( Slider ); Default( 0.6 );  Range( 0.0, 1.0 );  UiGroup( "Style,5/30" ); >;

// ---- Low poly ----
float g_flFacets       < UiType( Slider ); Default( 6.0 );  Range( 3.0, 16.0 ); UiGroup( "Low Poly,20/10" ); >;
float g_flFlatTop      < UiType( Slider ); Default( 0.45 ); Range( 0.0, 0.95 ); UiGroup( "Low Poly,20/20" ); >;

// ---- Glass ----
float3 g_vGlassTint    < UiType( Color ); Default3( 0.86, 0.93, 1.0 );           UiGroup( "Glass,30/10" ); >;
float g_flRefraction   < UiType( Slider ); Default( 0.035 ); Range( 0.0, 0.2 ); UiGroup( "Glass,30/20" ); >;
float g_flBumpStrength < UiType( Slider ); Default( 0.8 );  Range( 0.0, 3.0 );  UiGroup( "Glass,30/30" ); >;
float g_flDropRoughness< UiType( Slider ); Default( 0.05 ); Range( 0.0, 1.0 );  UiGroup( "Glass,30/40" ); >;

// ---- Drop look ----
float g_flEdgeDark     < UiType( Slider ); Default( 0.55 ); Range( 0.0, 1.0 );  UiGroup( "Drop Look,35/10" ); >;
float g_flDropFocus    < UiType( Slider ); Default( 0.25 ); Range( 0.0, 1.0 );  UiGroup( "Drop Look,35/20" ); >;
float g_flGlint        < UiType( Slider ); Default( 1.5 );  Range( 0.0, 8.0 );  UiGroup( "Drop Look,35/30" ); >;

// ---- Condensation (fogged glass) ----
float3 g_vCondensationColor     < UiType( Color ); Default3( 0.55, 0.62, 0.7 );           UiGroup( "Condensation,40/10" ); >;
float g_flFog          < UiType( Slider ); Default( 0.7 );  Range( 0.0, 1.0 );  UiGroup( "Condensation,40/20" ); >;
float g_flFogBlur      < UiType( Slider ); Default( 4.0 ); Range( 0.0, 7.0 );  UiGroup( "Condensation,40/30" ); >;
float g_flFogOpacity   < UiType( Slider ); Default( 0.25 ); Range( 0.0, 1.0 );  UiGroup( "Condensation,40/40" ); >;

// ------------------------------------------------------------------------------------
float N21( float2 p )
{
	p = frac( p * float2( 123.34, 345.45 ) );
	p += dot( p, p + 34.345 );
	return frac( p.x * p.y );
}

float3 N13( float p )
{
	float3 p3 = frac( float3( p, p, p ) * float3( 0.1031, 0.11369, 0.13787 ) );
	p3 += dot( p3, p3.yzx + 19.19 );
	return frac( float3( ( p3.x + p3.y ) * p3.z, ( p3.x + p3.z ) * p3.y, ( p3.y + p3.z ) * p3.x ) );
}

float Saw( float b, float t )
{
	return smoothstep( 0.0, b, t ) * smoothstep( 1.0, b, t );
}

// Polygonal (faceted) drop. d = offset from centre, r = radius.
// Returns xy = slope (points away from centre, constant per facet), z = coverage.
float3 FacetDrop( float2 d, float r )
{
	if ( r <= 0.0001 ) return float3( 0, 0, 0 );
	float seg = 6.2831853 / g_flFacets;
	float ang = atan2( d.y, d.x );
	float qa = ( floor( ang / seg ) + 0.5 ) * seg;
	float2 dir = float2( cos( qa ), sin( qa ) );
	float pd = dot( d, dir );                       // distance to this facet's edge
	float aa = max( fwidth( pd ), 0.0001 );
	float mask = 1.0 - smoothstep( r - aa, r + aa, pd );
	float rim = step( r * g_flFlatTop, pd );        // 0 = flat top face, 1 = sloped rim facet
	float2 n = dir * lerp( 0.08, 1.0, rim );
	return float3( n * mask, mask );
}

// Real water drop: round dome, slope grows towards the rim (like a lens)
float3 RoundDrop( float2 d, float r )
{
	if ( r <= 0.0001 ) return float3( 0, 0, 0 );
	float len = length( d );
	float aa = max( fwidth( len ), 0.0001 );
	float mask = 1.0 - smoothstep( r - aa * 1.5, r + aa * 0.5, len );
	float x = saturate( len / r );
	float2 n = ( d / max( len, 0.0001 ) ) * ( x / sqrt( max( 1.0 - x * x * 0.92, 0.08 ) ) ) * 0.55;
	return float3( n * mask, mask );
}

float3 Drop( float2 d, float r )
{
	if ( g_flRealism >= 0.999 ) return RoundDrop( d, r );
	if ( g_flRealism <= 0.001 ) return FacetDrop( d, r );
	return lerp( FacetDrop( d, r ), RoundDrop( d, r ), g_flRealism );
}

float Noise( float2 p )
{
	float2 i = floor( p ); float2 f = frac( p );
	f = f * f * ( 3.0 - 2.0 * f );
	float a = N21( i ), b = N21( i + float2( 1, 0 ) ), c = N21( i + float2( 0, 1 ) ), e = N21( i + float2( 1, 1 ) );
	return lerp( lerp( a, b, f.x ), lerp( c, e, f.x ), f.y );
}

// Tiny misty droplets that cover real wet glass
float3 MicroDrops( float2 uv )
{
	uv *= 55.0;
	float2 id = floor( uv );
	float2 gv = frac( uv ) - 0.5;
	float3 n = N13( id.x * 71.3 + id.y * 913.7 );
	float on = step( 1.0 - g_flMicroDrops * 0.85, n.z );
	return RoundDrop( gv - ( n.xy - 0.5 ) * 0.6, lerp( 0.08, 0.22, n.x ) * on );
}

// Beaded drops that grow, sit, and vanish
float3 StaticDrops( float2 uv, float t )
{
	uv *= 10.0;
	float2 id = floor( uv );
	float2 gv = frac( uv ) - 0.5;
	float3 n = N13( id.x * 107.45 + id.y * 3543.654 );
	float2 p = ( n.xy - 0.5 ) * 0.6;
	float life = frac( t * 0.6 + n.z );
	float grow = smoothstep( 0.0, 0.2, life ) * ( 1.0 - step( 0.9, life ) );
	float exists = step( 1.0 - g_flStaticDrops * g_flRainAmount, frac( n.x * 7.31 + n.y * 3.1 ) );
	float r = lerp( 0.06, 0.2, frac( n.z * 10.0 ) ) * grow * exists;
	return Drop( gv - p, r );
}

// Sliding drops + trails. Returns xy = slope, z = coverage, w = cleared-trail amount
float4 SlideLayer( float2 UV, float t, float seed )
{
	float2 uv = UV;
	uv.y += t * 0.75;
	float2 a = float2( 6.0, 1.0 );
	float2 grid = a * 2.0;
	float2 id = floor( uv * grid );
	float colShift = N21( float2( id.x, seed ) );
	uv.y += colShift;
	id = floor( uv * grid );
	float3 n = N13( id.x * 35.2 + id.y * 2376.1 + seed * 17.0 );
	float2 st = frac( uv * grid ) - float2( 0.5, 0.0 );

	// wiggly path (fixed to the glass, not the moving grid)
	float x = n.x - 0.5;
	float wy = UV.y * 20.0;
	float wiggle = sin( wy + sin( wy ) );
	x += wiggle * ( 0.5 - abs( x ) ) * ( n.z - 0.5 );
	x *= 0.7;

	// stick-slip fall inside the cell
	float ti = frac( t + n.z );
	float y = ( Saw( 0.85, ti ) - 0.5 ) * 0.9 + 0.5;

	float2 md = ( st - float2( x, y ) ) * a.yx;
	md.y *= lerp( 1.0, md.y > 0.0 ? 1.45 : 0.9, g_flRealism );      // gravity: fat bottom, narrow top
	float3 mainDrop = Drop( md, 0.28 );

	// trail left above the drop
	float r = sqrt( smoothstep( 1.0, y, st.y ) );
	float cd = abs( st.x - x );
	float trailFront = smoothstep( -0.02, 0.02, st.y - y );
	float trail = smoothstep( 0.23 * r, 0.15 * r * r, cd ) * trailFront * r * r;

	// little beads left behind in the trail (stationary on the glass)
	float k = UV.y * grid.y * 5.0;
	float dy = ( frac( k ) - 0.5 ) / 5.0;
	float beadOn = step( 0.45, N21( float2( floor( k ), id.x + seed ) ) ) * trailFront * step( 0.05, r );
	float3 bead = Drop( float2( st.x - x, dy ) * a.yx, 0.12 * r * beadOn );

	float3 drop = mainDrop.z > 0.0 ? mainDrop : bead;
	return float4( drop, trail );
}

float3 SampleScene( float2 uv, float mip )
{
	return g_tFrameBufferCopyTexture.SampleLevel( g_sTrilinearMirror, uv * g_vFrameBufferCopyInvSizeAndUvScale.zw, mip ).rgb;
}

[shader( "pixel" )] float4 MainPs( PixelInput i ) : SV_Target0
{
	float3 vPositionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
	float3 nW = normalize( i.vNormalWs );
	// Works at any rotation: drops run "downhill" along the glass (gravity projected onto the surface),
	// then the Drop Angle setting can swing that direction (e.g. wind pushing drops sideways).
	float3 gravityUp = float3( 0, 0, 1 );
	float3 up = gravityUp - nW * dot( gravityUp, nW );
	if ( length( up ) < 0.15 ) up = normalize( i.vTangentVWs.xyz );   // nearly flat glass (skylight): use the mesh's own V axis
	up = normalize( up );
	float3 side = normalize( cross( up, nW ) );
	float ang = radians( g_flDropAngle );
	float3 up2 = up * cos( ang ) + side * sin( ang );
	side = normalize( cross( up2, nW ) );
	up = up2;

	float2 uv = float2( dot( vPositionWs, side ), dot( vPositionWs, up ) ) / g_flDropScale;
	float t = g_flTime * g_flSlideSpeed;

	float layer1 = saturate( g_flRainAmount * 2.0 );
	float layer2 = saturate( g_flRainAmount * 2.0 - 1.0 );

	float4 s1 = SlideLayer( uv, t, 1.0 );
	float4 s2 = SlideLayer( uv * 1.85, t, 7.31 );
	float3 st = StaticDrops( uv, t );
	float3 micro = MicroDrops( uv ) * g_flRealism;
	if ( st.z <= 0.0 ) st = micro * float3( 0.6, 0.6, 1.0 );

	s1 *= layer1;
	s2 *= layer2;

	// combine (sliding drops win over static ones)
	float2 slope = st.xy;
	float cover = st.z;
	if ( s2.z > 0.0 ) { slope = s2.xy; cover = s2.z; }
	if ( s1.z > 0.0 ) { slope = s1.xy; cover = s1.z; }
	float clear = saturate( max( max( s1.w, s2.w ), cover ) );

	// refraction: drops act like little lenses
	float2 screenUv = i.vPositionSs.xy * g_vInvViewportSize.xy;
	float2 refrUv = screenUv - float2( slope.x, -slope.y ) * g_flRefraction * ( 1.0 + 1.5 * g_flRealism );

	float patches = Noise( uv * 1.3 ) * 0.6 + Noise( uv * 3.7 + 11.0 ) * 0.4;
	float fogAmt = g_flFog * lerp( 1.0, saturate( patches * 1.6 - 0.15 ), g_flFogPatchiness );
	float fog = fogAmt * ( 1.0 - clear );
	float3 sharp = SampleScene( refrUv, 0 );
	float3 blurred = SampleScene( refrUv, g_flFogBlur );
	float3 bg = lerp( sharp, blurred, fog );
	bg = lerp( bg, g_vCondensationColor * ( 0.5 + dot( blurred, float3( 0.3, 0.59, 0.11 ) ) ), fog * g_flFogOpacity );
	bg *= g_vGlassTint;

	// Drop shading: like real water, the sloped rim refracts the darker surroundings,
	// the flat top focuses light, and one facet catches a bright glint.
	float slopeLen = length( slope );
	float rim = saturate( slopeLen * 1.6 - 0.4 ) * cover;
	float top = cover * ( 1.0 - rim );
	bg *= lerp( 1.0, 1.0 - g_flEdgeDark, rim );
	bg *= 1.0 + g_flDropFocus * top;

	float2 glintDir = float2( -0.6, 0.8 );                  // facet facing up-left catches the light
	float facing = dot( slope / max( slopeLen, 0.0001 ), glintDir );
	float glintFacet = step( 0.8, facing ) * rim;
	float glintRound = smoothstep( 0.18, 0.05, length( slope - glintDir * 0.45 ) ) * cover;
	float glint = lerp( glintFacet, glintRound, g_flRealism );
	float sceneLum = dot( blurred, float3( 0.3, 0.59, 0.11 ) );
	bg += glint * g_flGlint * ( 0.15 + sceneLum );          // flares up when lightning lights the outside

	Material m = Material::Init( i );
	m.Albedo = 0;
	m.Emission = bg;
	m.Normal = normalize( nW + ( side * slope.x + up * slope.y ) * g_flBumpStrength );
	m.Roughness = lerp( lerp( 0.08, 0.35, fog ), g_flDropRoughness, cover );
	m.Metalness = 0;
	m.AmbientOcclusion = 1;
	m.Opacity = 1;

	float4 col = ShadingModelStandard::Shade( m );
	col.a = 1;
	return col;
}

#endif // PS

