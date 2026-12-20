using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Cinema.UI;

/// <summary>Names over the heads of people nearby, with what they just said.</summary>
[StyleSheet( "Social.scss" )]
public sealed class NameTags : Panel
{
	private const float Range = 900f;

	private sealed class Tag
	{
		public Panel Root;
		public Label Name;
		public Label Said;
	}

	private readonly Dictionary<Player, Tag> _tags = new();

	public override void Tick()
	{
		var camera = Game.ActiveScene?.Camera;
		if ( !camera.IsValid() || !Player.Local.IsValid() ) return;

		foreach ( var gone in _tags.Keys.Where( p => !p.IsValid() ).ToArray() )
		{
			_tags[gone].Root.Delete();
			_tags.Remove( gone );
		}

		foreach ( var player in Game.ActiveScene.GetAllComponents<Player>() )
		{
			if ( player == Player.Local ) continue;
			if ( !_tags.TryGetValue( player, out var tag ) ) _tags[player] = tag = Make();

			var head = player.WorldPosition + Vector3.Up * (player.InGame ? player.Ball.Radius + 45f : 84f);
			var distance = head.Distance( camera.WorldPosition );
			var isVisible = distance < Range && Vector3.Dot( camera.WorldRotation.Forward, head - camera.WorldPosition ) > 0f
				&& !Game.ActiveScene.Trace.Ray( camera.WorldPosition, head ).IgnoreGameObjectHierarchy( Player.Local.GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).Run().Hit;
			tag.Root.SetClass( "shown", isVisible );
			if ( !isVisible ) continue;

			var screen = camera.PointToScreenPixels( head ) * ScaleFromScreen;
			tag.Root.Style.Left = Length.Pixels( screen.x );
			tag.Root.Style.Top = Length.Pixels( screen.y );
			tag.Name.Text = player.Network.Owner?.DisplayName ?? "";
			var said = ChatBox.Lines.LastOrDefault( l => l.From == player.Network.Owner?.Id );
			tag.Said.Text = said is { } line && line.Age < 6f ? line.Text : "";
			tag.Said.SetClass( "shown", tag.Said.Text != "" );
		}
	}

	private Tag Make()
	{
		var root = Add.Panel( "tag" );
		var said = root.AddChild<Label>( "said" );
		return new Tag { Root = root, Said = said, Name = root.AddChild<Label>( "name" ) };
	}
}
