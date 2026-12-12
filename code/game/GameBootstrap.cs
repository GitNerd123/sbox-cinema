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

    /// <summary>
    /// Camera used while no local player exists (editor play with a failed spawn, loading, death).
    /// If unset, the first camera in the scene that isn't part of a player is used.
    /// </summary>
    [Property]
    public CameraComponent FallbackCamera { get; set; }

    private TimeSince _timeSinceStart;
    private bool _spawnedLocal;

    protected override void OnStart()
    {
        _timeSinceStart = 0;

        if (StartServer && !Networking.IsActive)
        {
            Networking.CreateLobby();
        }
    }

    protected override void OnUpdate()
    {
        // OnActive may not fire (e.g. no lobby could be created); make sure someone gets a body.
        if (!_spawnedLocal && _timeSinceStart > 1f && !Scene.GetAllComponents<Player>().Any())
        {
            Log.Warning("GameBootstrap: no player after 1s, spawning the local player directly");
            SpawnPlayer(Connection.Local ?? Connection.Host);
        }

        if (!FallbackCamera.IsValid())
        {
            FallbackCamera = Scene.GetAllComponents<CameraComponent>()
                .FirstOrDefault(c => c.GetComponentInParent<Player>() is null);
        }

        // The player camera takes over once it exists.
        if (FallbackCamera.IsValid())
            FallbackCamera.Enabled = !Player.Local.IsValid();
    }

    public void OnActive(Connection channel)
    {
        Log.Info($"{channel.DisplayName} has joined the game");
        SpawnPlayer(channel);
    }

    private void SpawnPlayer(Connection channel)
    {
        if (_spawnedLocal && channel == Connection.Local)
            return;
        if (channel == Connection.Local)
            _spawnedLocal = true;

        var name = channel?.DisplayName ?? "Local";
        var spawn = GetSpawnTransform();
        GameObject obj;

        if (PlayerPrefab.IsValid())
        {
            obj = PlayerPrefab.Clone(spawn, name: $"Player - {name}");
        }
        else
        {
            obj = Player.Build(spawn, $"Player - {name}");
        }

        var player = obj.Components.Get<Player>();
        player.Money = StartingMoney;
        if (Networking.IsActive)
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
