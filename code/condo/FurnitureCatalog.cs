using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

/// <summary>Where a piece can be put.</summary>
public enum FurnitureSpot
{
	/// <summary>On top of something: the floor, a table, a shelf.</summary>
	Floor,
	/// <summary>Against a wall, its back to it.</summary>
	Wall,
	/// <summary>Anywhere, for building.</summary>
	Free
}

/// <summary>Something people can buy and put in their condo.</summary>
public sealed class FurnitureItem
{
	public string Key { get; init; }
	public string Name { get; init; }
	public string Category { get; init; }
	public int Price { get; init; }
	public FurnitureSpot Spot { get; init; } = FurnitureSpot.Floor;

	/// <summary>The model, or null for a building block made of <see cref="Size"/> and <see cref="Material"/>.</summary>
	public string Model { get; init; }
	/// <summary>Which way the model's front points, in degrees from +X.</summary>
	public float Front { get; init; }
	public float Scale { get; init; } = 1f;
	public string Skin { get; init; }
	public bool Solid { get; init; } = true;

	public Vector3 Size { get; init; }
	public string Material { get; init; }
	public Color Tint { get; init; } = Color.White;

	/// <summary>Seats, relative to the middle of the bottom, facing the front.</summary>
	public Vector3[] Seats { get; init; } = System.Array.Empty<Vector3>();
	public float SeatFeet { get; init; } = 2f;
	/// <summary>Gives light, can be switched with use.</summary>
	public Color? Light { get; init; }
	public float LightHeight { get; init; } = 40f;
	public SnackKind Snack { get; init; }

	public string Icon => $"ui/furniture/{Key}.png";
}

public static class FurnitureCatalog
{
	private const string Plaster = "materials/plaster/plaster_generic_01.vmat";
	private const string Wood = "materials/wood/floor/wooden_flooring_b.vmat";
	private const string Panel = "materials/wood/woodpanelwall/woodpanelwall_04.vmat";
	private const string Marble = "materials/marble/marble_generic_01.vmat";
	private const string Glow = "materials/glow_tint.vmat";
	private static readonly Color Warm = new( 1f, 0.62f, 0.3f );
	private static readonly Color Flame = new( 1f, 0.45f, 0.16f );
	private static readonly Vector3[] Three = { new( 0, -30, 0 ), new( 0, 0, 0 ), new( 0, 30, 0 ) };
	private static readonly Vector3[] One = { new( 0, 0, 0 ) };

	public static readonly FurnitureItem[] All =
	{
		new() { Key = "sofa", Name = "Leather Sofa", Category = "Seats", Price = 150, Model = "models/sofa_02.vmdl", Seats = Three },
		new() { Key = "sofa_deluxe", Name = "Velvet Sofa", Category = "Seats", Price = 260, Model = "models/sofa_03/sofa_03.vmdl", Seats = Three },
		new() { Key = "beanbag_red", Name = "Red Bean Bag", Category = "Seats", Price = 60, Model = "models/props/beanbag/beanbag.vmdl", Tint = new Color( 0.9f, 0.25f, 0.35f ), Seats = One, SeatFeet = -6f },
		new() { Key = "beanbag_blue", Name = "Blue Bean Bag", Category = "Seats", Price = 60, Model = "models/props/beanbag/beanbag.vmdl", Tint = new Color( 0.25f, 0.5f, 0.95f ), Seats = One, SeatFeet = -6f },
		new() { Key = "deckchair", Name = "Deck Chair", Category = "Seats", Price = 45, Model = "models/indoor/deckchair/deckchair.vmdl", Front = -90f, Scale = 1.3f, Seats = One, SeatFeet = 0f },

		new() { Key = "coffee_table", Name = "Coffee Table", Category = "Tables", Price = 70, Model = "models/modern_coffee_table_01.vmdl" },
		new() { Key = "round_table", Name = "Round Table", Category = "Tables", Price = 55, Model = "models/round_wooden_table_01.vmdl", Scale = 0.9f },
		new() { Key = "picnic_table", Name = "Picnic Table", Category = "Tables", Price = 90, Model = "models/wooden_picnic_table.vmdl" },

		new() { Key = "lamp", Name = "Floor Lamp", Category = "Lights", Price = 50, Model = "models/props/lamps/lamp_01.vmdl", Scale = 1.2f, Skin = "on", Light = Warm, LightHeight = 52f },
		new() { Key = "lantern", Name = "Red Lantern", Category = "Lights", Price = 25, Model = "models/lantern/lantern.vmdl", Scale = 1.3f, Light = Flame, LightHeight = 16f },
		new() { Key = "candle", Name = "Candle", Category = "Lights", Price = 10, Model = "models/props/candles/candle_01.vmdl", Solid = false, Light = Flame, LightHeight = 12f },
		new() { Key = "neon_pink", Name = "Pink Neon Tube", Category = "Lights", Price = 40, Spot = FurnitureSpot.Wall, Size = new( 3, 80, 3 ), Material = Glow, Tint = new Color( 0.5f, 0.015f, 0.13f ), Light = new Color( 1f, 0.2f, 0.6f ), LightHeight = 2f },
		new() { Key = "neon_blue", Name = "Blue Neon Tube", Category = "Lights", Price = 40, Spot = FurnitureSpot.Wall, Size = new( 3, 80, 3 ), Material = Glow, Tint = new Color( 0.01f, 0.09f, 0.55f ), Light = new Color( 0.2f, 0.5f, 1f ), LightHeight = 2f },
		new() { Key = "neon_green", Name = "Green Neon Tube", Category = "Lights", Price = 40, Spot = FurnitureSpot.Wall, Size = new( 3, 80, 3 ), Material = Glow, Tint = new Color( 0.015f, 0.45f, 0.05f ), Light = new Color( 0.2f, 1f, 0.4f ), LightHeight = 2f },

		new() { Key = "plant", Name = "Potted Plant", Category = "Decor", Price = 30, Model = "models/potted_plant_02.vmdl", Scale = 1.4f },
		new() { Key = "vase", Name = "Big Vase", Category = "Decor", Price = 65, Model = "models/vase/vase_01.vmdl", Scale = 0.55f },
		new() { Key = "rug_red", Name = "Red Rug", Category = "Decor", Price = 40, Model = "models/props/rugs/rug_a2.vmdl", Scale = 1.2f, Solid = false, Tint = new Color( 1f, 0.5f, 0.5f ) },
		new() { Key = "rug_blue", Name = "Blue Rug", Category = "Decor", Price = 40, Model = "models/props/rugs/rug_a2.vmdl", Scale = 1.2f, Solid = false, Tint = new Color( 0.5f, 0.6f, 1f ) },
		new() { Key = "angel", Name = "Angel Statue", Category = "Decor", Price = 900, Model = "pr/woman_statue_01.vmdl", Scale = 2f },
		new() { Key = "dragon", Name = "Golden Dragon", Category = "Decor", Price = 1500, Model = "pr/dragon_statue.vmdl", Scale = 2.2f, Tint = new Color( 1f, 0.8f, 0.5f ) },
		new() { Key = "tub", Name = "Popcorn Tub", Category = "Decor", Price = 15, Model = "models/popcorn_tub/popcorn_tub_01.vmdl", Scale = 0.7f },

		new() { Key = "popcorn_machine", Name = "Popcorn Machine", Category = "Fun", Price = 600, Model = "models/popcornmachine/popcornmachine.vmdl", Scale = 0.9f, Snack = SnackKind.Popcorn },
		new() { Key = "vending", Name = "Vending Machine", Category = "Fun", Price = 750, Model = "models/vendingmachine/vendingmachine.vmdl", Snack = SnackKind.Soda },
		new() { Key = "jukebox", Name = "Jukebox", Category = "Fun", Price = 800, Model = "models/newcliffy/jukebox.vmdl", Front = 90f, Light = new Color( 0.6f, 0.4f, 1f ), LightHeight = 45f },
		new() { Key = "speaker", Name = "Tower Speaker", Category = "Fun", Price = 220, Model = "models/speakers90/s90.vmdl", Front = 90f },
		new() { Key = "arcade", Name = "Arcade Cabinet", Category = "Fun", Price = 500, Model = "models/arcade/cabinet/cabinet.vmdl" },

		new() { Key = "block_wall", Name = "White Wall", Category = "Building", Price = 20, Spot = FurnitureSpot.Free, Size = new( 8, 128, 128 ), Material = Plaster, Tint = new Color( 0.85f, 0.83f, 0.8f ) },
		new() { Key = "block_wall_wood", Name = "Wood Wall", Category = "Building", Price = 25, Spot = FurnitureSpot.Free, Size = new( 8, 128, 128 ), Material = Panel },
		new() { Key = "block_half", Name = "Half Wall", Category = "Building", Price = 12, Spot = FurnitureSpot.Free, Size = new( 8, 64, 48 ), Material = Panel },
		new() { Key = "block_counter", Name = "Marble Counter", Category = "Building", Price = 45, Spot = FurnitureSpot.Free, Size = new( 28, 96, 40 ), Material = Marble },
		new() { Key = "block_platform", Name = "Wood Platform", Category = "Building", Price = 20, Spot = FurnitureSpot.Free, Size = new( 96, 96, 8 ), Material = Wood },
		new() { Key = "block_step", Name = "Step", Category = "Building", Price = 8, Spot = FurnitureSpot.Free, Size = new( 24, 64, 12 ), Material = Wood },
		new() { Key = "block_shelf", Name = "Shelf", Category = "Building", Price = 10, Spot = FurnitureSpot.Wall, Size = new( 16, 64, 3 ), Material = Wood },
		new() { Key = "block_cube", Name = "Cube", Category = "Building", Price = 10, Spot = FurnitureSpot.Free, Size = new( 32, 32, 32 ), Material = Plaster, Tint = new Color( 0.5f, 0.35f, 0.9f ) },
		new() { Key = "block_pillar", Name = "Marble Pillar", Category = "Building", Price = 30, Spot = FurnitureSpot.Free, Size = new( 20, 20, 128 ), Material = Marble },
		new() { Key = "block_glow", Name = "Glow Tile", Category = "Building", Price = 35, Spot = FurnitureSpot.Free, Size = new( 48, 48, 2 ), Material = Glow, Tint = new Color( 0.12f, 0.02f, 0.28f ) },
	};

	private static readonly Dictionary<string, FurnitureItem> ByKey = All.ToDictionary( i => i.Key );

	public static IEnumerable<string> Categories => All.Select( i => i.Category ).Distinct();

	public static FurnitureItem Get( string key ) => key != null && ByKey.TryGetValue( key, out var item ) ? item : null;
}
