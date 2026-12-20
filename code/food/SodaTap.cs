using System;
using Sandbox;

namespace Cinema;

/// <summary>
/// Pour your own soda. Foam rises faster than the drink and settles slowly: pour in one go and it spills,
/// take it too early and you paid for half a cup.
/// </summary>
public sealed class SodaTap : FoodStation
{
	/// <summary>Where the cup stands, relative to this object.</summary>
	[Property] public Vector3 CupOffset { get; set; } = new( 14f, 0, 0 );
	/// <summary>Height of the nozzle above the cup's bottom.</summary>
	[Property] public float NozzleHeight { get; set; } = 22f;
	[Property] public Color Drink { get; set; } = new( 0.25f, 0.08f, 0.03f );
	[Property] public float PourSpeed { get; set; } = 0.3f;
	[Property] public float FoamSpeed { get; set; } = 0.34f;
	[Property] public float FoamSettle { get; set; } = 0.16f;

	/// <summary>Drink in the cup, 1 = to the brim.</summary>
	[Sync( SyncFlags.FromHost )] public float Fill { get; set; }
	/// <summary>Foam on top, in the same units.</summary>
	[Sync( SyncFlags.FromHost )] public float Foam { get; set; }
	[Sync( SyncFlags.FromHost )] public float Spilled { get; set; }
	[Sync( SyncFlags.FromHost )] private bool Pouring { get; set; }

	private bool _sentPouring;
	private GameObject _cup;
	private GameObject _stream;
	private SoundHandle _pour;

	public override string Title => "Soda";
	public override string Hint => "Hold left click to pour. Let the foam settle, fill it to the line. E to take it.";
	protected override string StartText => "pour a soda";
	protected override string TakeText => "take the soda";

	protected override void Begin()
	{
		Fill = Foam = Spilled = 0;
		Pouring = false;
	}

	protected override void Finish( Player player )
	{
		Pouring = false;
		if ( Spilled > 0.12f )
			Give( player, SnackKind.Soda, 5, "Sticky! You spilled it everywhere", 0, "sounds/snack/cup_hit.sound" );
		else if ( Fill >= 0.88f )
			Give( player, SnackKind.Soda, 8, "PERFECT pour!", 8, "sounds/fun/score.sound" );
		else if ( Fill < 0.12f )
			Give( player, SnackKind.Soda, 0, "That cup is empty...", 0, "sounds/snack/cup_hit.sound" );
		else
			Give( player, SnackKind.Soda, Math.Max( 1, (int)(Fill * 8f) ), Fill > 0.6f ? "A decent cup" : "Mostly air...", 0, "sounds/snack/servicebell.sound" );
	}

	protected override void Released() => SetPouring( false );

	protected override void OnUpdate()
	{
		if ( IsMine )
		{
			var want = Input.Down( "attack1" );
			if ( want != _sentPouring ) SetPouring( want );
		}

		if ( !Networking.IsActive || Networking.IsHost ) Simulate();
		Show();
	}

	private void SetPouring( bool pouring )
	{
		_sentPouring = pouring;
		SendPouring( pouring );
	}

	[Rpc.Host]
	private void SendPouring( bool pouring ) => Pouring = pouring && IsBusy;

	/// <summary>Host only.</summary>
	private void Simulate()
	{
		if ( !IsBusy ) return;

		if ( Pouring )
		{
			Fill += PourSpeed * Time.Delta;
			Foam += FoamSpeed * Time.Delta;
		}
		Foam = MathF.Max( 0f, Foam - FoamSettle * Time.Delta * (Pouring ? 0.35f : 1f) );

		var over = Fill + Foam - 1f;
		if ( over <= 0f ) return;
		Spilled += over;
		var foam = MathF.Min( Foam, over );
		Foam -= foam;
		Fill = MathF.Min( Fill - (over - foam), 1f );
	}

	private void Show()
	{
		Loop( ref _pour, "sounds/cook/pour.sound", WorldPosition + Vector3.Up * 15f, IsBusy && Pouring ? 0.8f : 0f );

		if ( !IsBusy )
		{
			_cup?.Destroy();
			_cup = _stream = null;
			return;
		}

		if ( !_cup.IsValid() )
		{
			_cup = new GameObject( true, "Cup" ) { Parent = GameObject, LocalPosition = CupOffset, NetworkMode = NetworkMode.Never };
			_cup.Components.Create<ModelRenderer>().Model = Model.Load( "models/papercup/walker/w_papercup_red.vmdl" );

			_stream = new GameObject( true, "Stream" ) { Parent = GameObject, NetworkMode = NetworkMode.Never };
			var renderer = _stream.Components.Create<ModelRenderer>();
			renderer.Model = Model.Load( "models/dev/box.vmdl" ); // 50 unit cube
			renderer.MaterialOverride = Material.Load( "materials/food_tint.vmat" );
			renderer.Tint = Drink;
		}

		_stream.Enabled = Pouring;
		_stream.LocalPosition = CupOffset + Vector3.Up * (6f + NozzleHeight) * 0.5f;
		_stream.LocalScale = new Vector3( 0.6f / 50f, 0.6f / 50f, (NozzleHeight - 6f) / 50f );
	}

	protected override void OnDisabled() => Loop( ref _pour, null, default, 0f );
}
