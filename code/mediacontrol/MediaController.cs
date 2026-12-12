using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sandbox;

namespace Cinema;

/// <summary>
/// Owns one theater's media queue (the old <c>MediaController</c> + <c>ProjectorEntity</c> data).
/// The host holds the real queue and replicates it as JSON; every client's <see cref="ProjectorScreen"/>
/// plays <see cref="Playing"/> at <see cref="PlayPosition"/>. Put this on the screen object, which must be networked.
/// </summary>
public sealed class MediaController : Component
{
	public const int MaxQueue = 20;
	public const int MaxPerPlayer = 3;
	public const int MoneyPerLikePerMinute = 30;

	[Property] public string ScreenName { get; set; } = "Theater";

	[Sync] public string QueueJson { get; private set; } = "[]";
	[Sync] public string PlayingJson { get; private set; } = "";
	/// <summary>Seconds into <see cref="Playing"/>, updated by the host a few times a second.</summary>
	[Sync] public float PlayPosition { get; private set; }
	/// <summary>Changes every time a new media starts, so clients restart even for a repeated video.</summary>
	[Sync] public int PlayNonce { get; private set; }
	[Sync] public int SkipVotes { get; private set; }

	/// <summary>Extra seconds added to every YouTube item, in case a short ad slipped past detection.</summary>
	[Property] public float YouTubeGrace { get; set; } = 3f;
	/// <summary>The most time (per item) the queue waits for clients that are watching an ad. Stops an endless ad from hanging the queue.</summary>
	[Property] public float MaxAdPause { get; set; } = 90f;

	/// <summary>Raised on every client when a player in the theater asks to skip the ad.</summary>
	public event Action SkipAdRequested;

	public IReadOnlyList<Media> Queue => _queueCache;
	public Media Playing => _playingCache;

	// Host state
	private readonly List<Media> _queue = new();
	private Media _playing;
	private TimeSince _sinceStarted;
	private TimeSince _sinceSync;
	private int _nextId = 1;
	private readonly HashSet<Guid> _skipVoters = new();
	private readonly Dictionary<int, HashSet<Guid>> _voters = new();
	private readonly Dictionary<Guid, bool> _ratings = new();
	private readonly HashSet<Guid> _adViewers = new();
	private float _adPaused;

	// Client caches
	private List<Media> _queueCache = new();
	private Media _playingCache;
	private string _lastQueueJson, _lastPlayingJson;

	protected override void OnUpdate()
	{
		if ( _lastQueueJson != QueueJson )
		{
			_lastQueueJson = QueueJson;
			_queueCache = Deserialize<List<Media>>( QueueJson ) ?? new();
		}
		if ( _lastPlayingJson != PlayingJson )
		{
			_lastPlayingJson = PlayingJson;
			_playingCache = string.IsNullOrEmpty( PlayingJson ) ? null : Deserialize<Media>( PlayingJson );
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost ) return;

		if ( _playing == null )
		{
			if ( _queue.Count > 0 ) StartNext();
			return;
		}

		// The timer stops while clients show an ad (up to MaxAdPause), so ads never eat into the video.
		_adViewers.RemoveWhere( id => !Connection.All.Any( c => c.Id == id ) );
		if ( _adViewers.Count > 0 && _adPaused < MaxAdPause ) _adPaused += Time.Delta;

		var duration = _playing.Duration > 0 ? _playing.Duration : 600f;
		if ( _playing.Kind == MediaKind.YouTube ) duration += YouTubeGrace;
		var elapsed = _sinceStarted - _adPaused;
		// Advance right at the known end so no end screen / suggestions show.
		if ( elapsed > duration + 0.5f )
		{
			StartNext();
			return;
		}

		if ( _sinceSync > 0.5f )
		{
			_sinceSync = 0;
			PlayPosition = Math.Max( 0, elapsed );
		}
	}

	// ------------------------------------------------------------------ host logic

	private void Publish()
	{
		_queue.Sort( ( a, b ) => b.Score != a.Score ? b.Score.CompareTo( a.Score ) : a.Id.CompareTo( b.Id ) );
		QueueJson = JsonSerializer.Serialize( _queue );
		PlayingJson = _playing == null ? "" : JsonSerializer.Serialize( _playing );
	}

	private void StartNext()
	{
		FinishPlaying();

		_skipVoters.Clear();
		_ratings.Clear();
		_adViewers.Clear();
		_adPaused = 0;
		SkipVotes = 0;

		if ( _queue.Count > 0 )
		{
			_playing = _queue[0];
			_queue.RemoveAt( 0 );
			_voters.Remove( _playing.Id );
		}
		else _playing = null;

		_sinceStarted = 0;
		PlayPosition = 0;
		PlayNonce++;
		Publish();
	}

	private void FinishPlaying()
	{
		if ( _playing == null ) return;
		var net = _playing.Likes - _playing.Dislikes;
		if ( net <= 0 ) return;

		var player = Scene.GetAllComponents<Player>().FirstOrDefault( p => p.Network.Owner?.Id == _playing.RequestorId );
		if ( !player.IsValid() ) return;

		var minutes = (int)Math.Max( 1, Math.Floor( _sinceStarted / 60 ) );
		var earned = net * minutes * MoneyPerLikePerMinute;
		player.AddMoney( earned );
		Log.Info( $"Awarded {_playing.RequestorName} ${earned} for playing {_playing.Title}" );
	}

	private Player PlayerFor( Connection c ) => c == null ? null : Scene.GetAllComponents<Player>().FirstOrDefault( p => p.Network.Owner == c );

	private bool InTheater( Connection c )
	{
		var player = PlayerFor( c );
		return player.IsValid() && CinemaZone.Find( player.WorldPosition ) is { } zone && zone.Controller == this;
	}

	/// <summary>Number of players currently inside zones that belong to this screen.</summary>
	public int AudienceCount => Scene.GetAllComponents<Player>().Count( p => CinemaZone.Find( p.WorldPosition )?.Controller == this );

	/// <summary>Host adds media directly (also used by the console command).</summary>
	public async void AddRequest( string input, Connection requestor )
	{
		if ( _queue.Count >= MaxQueue ) return;
		if ( _queue.Count( m => m.RequestorId == requestor?.Id ) >= MaxPerPlayer ) return;

		var media = await Media.Create( input, requestor, _nextId++ );
		if ( media == null || !this.IsValid() ) return;

		media.Score = 1;
		_queue.Add( media );
		_voters[media.Id] = new HashSet<Guid> { media.RequestorId };
		Publish();
		Log.Info( $"[{ScreenName}] {media.RequestorName} queued {media.Title}" );
	}

	[Rpc.Host]
	public void RequestMedia( string input )
	{
		var caller = Rpc.Caller;
		if ( string.IsNullOrWhiteSpace( input ) || input.Length > 400 ) return;
		if ( !InTheater( caller ) ) return;
		AddRequest( input, caller );
	}

	[Rpc.Host]
	public void RemoveMedia( int id )
	{
		var m = _queue.FirstOrDefault( x => x.Id == id );
		if ( m == null || m.RequestorId != Rpc.CallerId ) return;
		_queue.Remove( m );
		_voters.Remove( id );
		Publish();
	}

	[Rpc.Host]
	public void VoteMedia( int id, bool up )
	{
		var caller = Rpc.Caller;
		var m = _queue.FirstOrDefault( x => x.Id == id );
		if ( m == null || !InTheater( caller ) ) return;
		if ( !_voters.TryGetValue( id, out var set ) ) _voters[id] = set = new();
		// One vote per player per entry: voting down removes your up vote.
		if ( up ) { if ( !set.Add( caller.Id ) ) return; m.Score++; }
		else { if ( !set.Remove( caller.Id ) ) return; m.Score--; }
		Publish();
	}

	/// <summary>
	/// Vote to skip what is playing. The requestor can skip their own media at once; otherwise
	/// half of the audience has to agree.
	/// </summary>
	[Rpc.Host]
	public void VoteSkip()
	{
		var caller = Rpc.Caller;
		if ( _playing == null || !InTheater( caller ) ) return;

		_skipVoters.Add( caller.Id );
		SkipVotes = _skipVoters.Count;

		var needed = Math.Max( 1, (int)Math.Ceiling( AudienceCount / 2f ) );
		if ( caller.Id == _playing.RequestorId || _skipVoters.Count >= needed )
			StartNext();
	}

	/// <summary>
	/// A client tells the host whether its screen is showing an ad. While anyone is, the host pauses the
	/// length timer (capped by <see cref="MaxAdPause"/>).
	/// </summary>
	[Rpc.Host]
	public void ReportAd( int nonce, bool inAd )
	{
		var caller = Rpc.Caller;
		if ( _playing == null || nonce != PlayNonce || caller == null ) return;
		if ( inAd ) _adViewers.Add( caller.Id ); else _adViewers.Remove( caller.Id );
	}

	/// <summary>Any player in the theater can ask every client's screen to skip the ad now.</summary>
	[Rpc.Broadcast]
	public void SkipAd()
	{
		if ( !InTheater( Rpc.Caller ) ) return;
		SkipAdRequested?.Invoke();
	}

	[Rpc.Host]
	public void RateMedia( bool like )
	{
		var caller = Rpc.Caller;
		if ( _playing == null || !InTheater( caller ) || caller.Id == _playing.RequestorId ) return;
		if ( _ratings.TryGetValue( caller.Id, out var prev ) )
		{
			if ( prev == like ) return;
			if ( prev ) _playing.Likes--; else _playing.Dislikes--;
		}
		_ratings[caller.Id] = like;
		if ( like ) _playing.Likes++; else _playing.Dislikes++;
		Publish();
	}

	/// <summary>A direct video learned its real length (reported by the host's display).</summary>
	public void ReportDuration( int nonce, float duration )
	{
		if ( Networking.IsActive && !Networking.IsHost ) return;
		if ( _playing == null || nonce != PlayNonce || _playing.Duration > 0 || duration <= 0 ) return;
		_playing.Duration = duration;
		Publish();
	}

	private static T Deserialize<T>( string json )
	{
		try { return JsonSerializer.Deserialize<T>( json ); }
		catch ( Exception e ) { Log.Warning( $"Bad media json: {e.Message}" ); return default; }
	}

	[ConCmd( "cinema_skipad" )]
	public static void SkipAdCmd()
	{
		var player = Player.Local;
		if ( !player.IsValid() ) return;
		CinemaZone.Find( player.WorldPosition )?.Controller?.SkipAd();
	}

	[ConCmd( "cinema_queue" )]
	public static void QueueCmd( string input )
	{
		var player = Player.Local;
		if ( !player.IsValid() ) return;
		CinemaZone.Find( player.WorldPosition )?.Controller?.RequestMedia( input );
	}
}
