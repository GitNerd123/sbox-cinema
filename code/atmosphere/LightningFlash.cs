using System;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>
/// Storm lightning: every so often the sun and sky flash bright a few times, then settle back.
/// Put it on the Sun (DirectionalLight). Optionally hook up the SkyBox and a thunder sound.
/// </summary>
public sealed class LightningFlash : Component
{
	[Property] public DirectionalLight Sun { get; set; }
	[Property] public SkyBox2D Sky { get; set; }
	[Property] public SoundEvent Thunder { get; set; }

	[Property, Group( "Timing" )] public float MinInterval { get; set; } = 7f;
	[Property, Group( "Timing" )] public float MaxInterval { get; set; } = 18f;
	[Property, Group( "Timing" )] public float ThunderDelayMin { get; set; } = 0.4f;
	[Property, Group( "Timing" )] public float ThunderDelayMax { get; set; } = 2.5f;

	[Property, Group( "Look" )] public Color FlashColor { get; set; } = new Color( 0.85f, 0.9f, 1f );
	[Property, Group( "Look" )] public float FlashBrightness { get; set; } = 6f;

	Color baseSun;
	Color baseSky;
	float nextStrike;
	float strikeStart = -100f;
	float[] pulses = Array.Empty<float>(); // start times (relative) of each pulse
	bool thunderPlayed = true;
	float thunderAt;
	float strikePower = 1f;
	float thunderVolume = 1f;

	protected override void OnStart()
	{
		Sun ??= Components.Get<DirectionalLight>();
		Sky ??= Scene.GetAllComponents<SkyBox2D>().FirstOrDefault();
		if ( Sun != null ) baseSun = Sun.LightColor;
		if ( Sky != null ) baseSky = Sky.Tint;
		nextStrike = Time.Now + Game.Random.Float( 2f, MaxInterval );
	}

	protected override void OnUpdate()
	{
		if ( Time.Now >= nextStrike ) Strike();

		float t = Time.Now - strikeStart;
		float flash = 0f;
		foreach ( var p in pulses )
		{
			float local = t - p;
			if ( local < 0f ) continue;
			// sharp attack, quick exponential decay
			flash = MathF.Max( flash, MathF.Exp( -local * 14f ) * strikePower );
		}

		if ( Sun != null ) Sun.LightColor = Lerp( baseSun, Mul( FlashColor, FlashBrightness ), flash );
		if ( Sky != null ) Sky.Tint = Lerp( baseSky, Mul( FlashColor, 1.6f ), flash );

		if ( !thunderPlayed && t >= thunderAt )
		{
			thunderPlayed = true;
			if ( Thunder != null )
			{
				// close strikes (short delay) are louder, far ones are a quieter rumble
				var handle = Sound.Play( Thunder, Scene.Camera?.WorldPosition ?? WorldPosition );
				if ( handle != null )
					handle.Volume = thunderVolume;
			}
		}
	}

	void Strike()
	{
		strikeStart = Time.Now;
		int count = Game.Random.Int( 1, 3 );
		pulses = new float[count];
		float at = 0f;
		for ( int i = 0; i < count; i++ )
		{
			pulses[i] = at;
			at += Game.Random.Float( 0.06f, 0.22f );
		}
		thunderPlayed = false;
		// random distance: bright close strikes thunder sooner
		float distance01 = Game.Random.Float( 0f, 1f );
		strikePower = 1f - 0.45f * distance01;
		thunderVolume = 1f - 0.55f * distance01;
		thunderAt = ThunderDelayMin + ( ThunderDelayMax - ThunderDelayMin ) * distance01;
		nextStrike = Time.Now + Game.Random.Float( MinInterval, MaxInterval );
	}

	static Color Mul( Color c, float s ) => new Color( c.r * s, c.g * s, c.b * s, c.a );

	static Color Lerp( Color a, Color b, float t ) =>
		new Color( a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a );
}
