using Sandbox;
using Sandbox.Citizen;

namespace Cinema;

/// <summary>
/// The player. Replaces the old <c>Player : AnimatedEntity</c>; the owning client drives movement
/// and input, and <c>[Sync]</c> properties replicate state to everyone else.
/// </summary>
public sealed partial class Player : Component, IEyes
{
    public const string ModelPath = "models/citizen/citizen.vmdl";

    /// <summary>The player owned by this client, or null before it has spawned.</summary>
    public static Player Local => _local.IsValid() ? _local : null;
    private static Player _local;

    [Property]
    public CharacterController Controller { get; set; }

    [Property]
    public SkinnedModelRenderer Body { get; set; }

    [Property]
    public CitizenAnimationHelper Animator { get; set; }

    [Property]
    public CameraComponent Camera { get; set; }

    /// <summary>The theater the player stands in, or null (lobby, outside). Local player only.</summary>
    public CinemaZone Zone { get; private set; }

    /// <summary>The chair this player sits in (the chair's host-owned OccupantId says so), or null.</summary>
    public CinemaChair Seat { get; private set; }
    public bool IsSeated => Seat.IsValid();

    [Sync]
    public bool ThirdPersonCamera { get; set; }

    /// <summary>How long this player has been on the server.</summary>
    public TimeSince TimeSinceJoinedServer { get; private set; }

    /// <summary>
    /// Builds a player entirely from code so the game works without a prefab.
    /// </summary>
    public static GameObject Build(Transform transform, string name = "Player")
    {
        var obj = new GameObject(true, name) { WorldTransform = transform };
        obj.Tags.Add("player");

        var controller = obj.Components.Create<CharacterController>();
        controller.Radius = 16;
        controller.Height = 72;

        var body = obj.Components.Create<SkinnedModelRenderer>();
        body.Model = Model.Load(ModelPath);

        var animator = obj.Components.Create<CitizenAnimationHelper>();
        animator.Target = body;

        var camObj = new GameObject(true, "Camera") { Parent = obj };
        var cam = camObj.Components.Create<CameraComponent>();
        cam.ZNear = 0.5f;

        var player = obj.Components.Create<Player>();
        player.Controller = controller;
        player.Body = body;
        player.Animator = animator;
        player.Camera = cam;
        return obj;
    }

    protected override void OnStart()
    {
        TimeSinceJoinedServer = 0;

        if (IsProxy)
        {
            if (Camera.IsValid())
                Camera.Enabled = false;
            return;
        }

        _local = this;
        EyeAngles = WorldRotation.Angles();
        if (Camera.IsValid())
            Camera.Enabled = true;
        LoadSave();
    }

    protected override void OnDestroy()
    {
        if (_local == this)
            _local = null;
    }

    protected override void OnUpdate()
    {
        UpdateSeat();
        UpdateBall();
        UpdateAnimation();
        if (IsProxy)
        {
            UpdateSnackModels();
            return;
        }

        Zone = CinemaZone.Find(WorldPosition);
        UpdateInput();
        UpdateEyes();
        UpdateCamera();
        UpdateSnackModels();
        TickBuild();
        TickSave();
        if (InGame)
            return;

        TickUse();
        TickSnack();
    }

    protected override void OnFixedUpdate()
    {
        if (IsProxy)
            return;

        MoveTick();
    }

    private void UpdateSeat()
    {
        var id = Network.Owner?.Id ?? Connection.Local?.Id ?? System.Guid.Empty;
        if (Seat.IsValid() && Seat.OccupantId == id)
            return;

        // Stood up (or the seat was freed): put the owner in front of the chair.
        if (Seat.IsValid() && !IsProxy)
            WorldPosition = Seat.EjectPosition;

        Seat = null;
        if (id == System.Guid.Empty)
            return;

        foreach (var chair in Scene.GetAllComponents<CinemaChair>())
        {
            if (chair.OccupantId == id)
            {
                Seat = chair;
                break;
            }
        }
    }

    [ConCmd("noclip")]
    private static void ToggleNoclip()
    {
        // @TODO: restrict to admins once the new permission API is wired up.
        if (Local is { } player)
            player.Noclip = !player.Noclip;
    }
}
