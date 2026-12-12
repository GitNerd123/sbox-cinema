using Sandbox;
using System.Linq;

namespace Cinema;

/// <summary>
/// Replaces the old <c>CinemaGame : GameManager</c>. Put one in the scene: it creates the lobby
/// and spawns a <see cref="Player"/> for every connection that joins.
/// </summary>
public sealed class GameBootstrap : Component, Component.INetworkListener
{
    /// <summary>
    /// Optional prefab for the player. If unset, a player is built from code (see <see cref="Player.Build"/>).
    /// </summary>
    [Property]
    public GameObject PlayerPrefab { get; set; }

    [Property]
    public bool StartServer { get; set; } = true;

    [Property]
    public int StartingMoney { get; set; } = 500; // @TEMP: carried over from the old ClientJoined

    protected override void OnStart()
    {
        if (StartServer && !Networking.IsActive)
        {
            Networking.CreateLobby();
        }
    }

    public void OnActive(Connection channel)
    {
        Log.Info($"{channel.DisplayName} has joined the game");

        var spawn = GetSpawnTransform();
        GameObject obj;

        if (PlayerPrefab.IsValid())
        {
            obj = PlayerPrefab.Clone(spawn, name: $"Player - {channel.DisplayName}");
        }
        else
        {
            obj = Player.Build(spawn, $"Player - {channel.DisplayName}");
        }

        var player = obj.Components.Get<Player>();
        player.Money = StartingMoney;
        obj.NetworkSpawn(channel);
    }

    public void OnDisconnected(Connection channel)
    {
        Log.Info($"{channel.DisplayName} has left the game");
    }

    private Transform GetSpawnTransform()
    {
        var spawns = Scene.GetAllComponents<SpawnPoint>().ToList();
        if (spawns.Count == 0)
        {
            return new Transform(Vector3.Up * 50f);
        }

        var tx = Game.Random.FromList(spawns).WorldTransform;
        tx.Position += Vector3.Up * 50f;
        return tx;
    }
}
