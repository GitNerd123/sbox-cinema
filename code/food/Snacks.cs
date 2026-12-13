using System.Collections.Generic;
using Sandbox;

namespace Cinema;

public enum SnackKind
{
	None,
	Popcorn,
	Soda,
	HotDog,
	Beer
}

/// <summary>Everything that differs between the things a player can hold, eat or drink, and throw.</summary>
public sealed class SnackInfo
{
	public string Name { get; init; }
	public int Price { get; init; }
	public int Bites { get; init; }
	public string Verb { get; init; } = "eat";
	public string WorldModel { get; init; }
	/// <summary>Size in a hand and in the air.</summary>
	public float WorldScale { get; init; } = 1f;
	public string ViewModel { get; init; }
	/// <summary>Resting place in camera space. The team's view models are authored in camera space, so zero for those.</summary>
	public Vector3 ViewOffset { get; init; }
	/// <summary>How far the view model travels towards the mouth.</summary>
	public Vector3 BiteOffset { get; init; } = new( -2f, 6f, 4f );
	public string EatSound { get; init; }
	public string BurstSound { get; init; }
	/// <summary>Left behind after a throw, null = nothing.</summary>
	public string EmptyModel { get; init; }
	/// <summary>Popcorn flies everywhere.</summary>
	public bool Kernels { get; init; }
	/// <summary>How drunk one sip makes you, 0..1.</summary>
	public float Alcohol { get; init; }

	public static SnackInfo Get( SnackKind kind ) => All.TryGetValue( kind, out var info ) ? info : null;

	private static readonly Dictionary<SnackKind, SnackInfo> All = new()
	{
		[SnackKind.Popcorn] = new()
		{
			Name = "Popcorn", Price = 30, Bites = 10,
			WorldModel = "models/popcorn_tub/popcorn_tub_01.vmdl", WorldScale = 0.65f,
			ViewModel = "models/popcorn_tub/v_popcorn_tub_01.vmdl", BiteOffset = new( -2f, 9f, 5f ),
			EatSound = "sounds/popcorn/popcorn_eat.sound", BurstSound = "sounds/popcorn/popcorn_explode.sound",
			EmptyModel = "models/popcorn_tub/popcorn_tub_empty.vmdl", Kernels = true
		},
		[SnackKind.Soda] = new()
		{
			Name = "Soda", Price = 5, Bites = 8, Verb = "drink",
			WorldModel = "models/papercup/walker/w_papercup_red.vmdl",
			ViewModel = "models/papercup/walker/w_papercup_red.vmdl", ViewOffset = new( 14f, -6.5f, -14f ), BiteOffset = new( -5f, 5f, 6f ),
			EatSound = "sounds/snack/slurp.sound", BurstSound = "sounds/snack/cup_hit.sound",
			EmptyModel = "models/papercup/walker/w_papercup_red.vmdl"
		},
		[SnackKind.HotDog] = new()
		{
			Name = "Hot dog", Price = 10, Bites = 5,
			WorldModel = "models/hotdog/w_hotdog_boxed.vmdl",
			ViewModel = "models/hotdog/v_hotdog_boxed.vmdl", BiteOffset = new( -1f, 4f, 2f ),
			EatSound = "sounds/popcorn/popcorn_eat.sound", BurstSound = "sounds/snack/splat.sound"
		},
		[SnackKind.Beer] = new()
		{
			Name = "Beer", Price = 8, Bites = 6, Verb = "drink",
			WorldModel = "models/sbox_props/beer_bottle/beer_bottle.vmdl", WorldScale = 1.1f,
			ViewModel = "models/sbox_props/beer_bottle/beer_bottle.vmdl", ViewOffset = new( 13f, -6f, -10f ), BiteOffset = new( -5f, 5f, 5f ),
			EatSound = "sounds/snack/slurp.sound", BurstSound = "sounds/snack/cup_hit.sound",
			EmptyModel = "models/sbox_props/beer_bottle/beer_bottle.vmdl", Alcohol = 0.12f
		}
	};
}
