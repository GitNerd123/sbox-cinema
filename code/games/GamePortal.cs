using Sandbox;

namespace Cinema;

/// <summary>Use it to play a mini game.</summary>
public sealed class GamePortal : Component, ICinemaUse
{
	[Property] public GameCourse Course { get; set; }
	/// <summary>Optional sign that shows the record.</summary>
	[Property] public TextRenderer Sign { get; set; }

	private TimeSince _sinceRequest = 10;

	public string UseText => $"play {Course?.Title}";
	public bool IsUsable( Player user ) => Course.IsValid() && !user.IsSeated && !user.InGame;

	public bool OnUse( Player user )
	{
		if ( _sinceRequest < 1f ) return false;
		_sinceRequest = 0;
		Course.RequestJoin();
		return false;
	}

	protected override void OnUpdate()
	{
		if ( Sign.IsValid() && Course.IsValid() ) Sign.Text = string.IsNullOrEmpty( Course.BestText ) ? "No record yet" : $"Best: {Course.BestText}";
	}
}
