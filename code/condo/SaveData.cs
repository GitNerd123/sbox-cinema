using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Cinema;

public sealed class SavedPiece
{
	public string Key { get; set; }
	public Vector3 Position { get; set; }
	public Angles Rotation { get; set; }
	public bool On { get; set; } = true;
}

/// <summary>
/// What a player keeps between visits. It lives on the player's own computer, so money and condo come along
/// to every server. That also means people can edit it: it is play money, the host only checks that it is sane.
/// </summary>
public sealed class SaveData
{
	public const string FileName = "condo-save.json";
	public const int MaxMoney = 10_000_000;

	public int Money { get; set; } = 500;
	public Dictionary<string, int> Items { get; set; } = new();
	public List<SavedPiece> Pieces { get; set; } = new();
	public int Walls { get; set; }
	public int Floor { get; set; }
	public bool Locked { get; set; }

	/// <summary>A first home: somewhere to sit in front of the TV.</summary>
	public static SaveData Starter()
	{
		SavedPiece Piece( string key, float x, float y, float yaw ) => new() { Key = key, Position = new Vector3( x, y, 0 ), Rotation = new Angles( 0, yaw, 0 ) };
		return new SaveData
		{
			Pieces =
			{
				Piece( "rug_red", 130, 0, 90 ),
				Piece( "sofa", 40, 0, 0 ),
				Piece( "coffee_table", 120, 0, 0 ),
				Piece( "lamp", 40, 80, 0 ),
				Piece( "plant", 280, 190, 0 ),
			}
		};
	}

	/// <summary>Throws out what can't be right.</summary>
	public SaveData Cleaned()
	{
		Money = Math.Clamp( Money, 0, MaxMoney );
		Items = (Items ?? new()).Where( i => FurnitureCatalog.Get( i.Key ) != null && i.Value > 0 ).ToDictionary( i => i.Key, i => Math.Min( i.Value, 99 ) );
		Pieces = (Pieces ?? new()).Where( p => p != null && FurnitureCatalog.Get( p.Key ) != null ).Take( Condo.MaxPieces ).ToList();
		return this;
	}
}
