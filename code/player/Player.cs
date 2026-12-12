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
    }

    protected override void OnDestroy()
    {
        if (_local == this)
            _local = null;
    }

    protected override void OnUpdate()
    {
        UpdateAnimation();

        if (IsProxy)
            return;

        UpdateInput();
        UpdateEyes();
        UpdateCamera();
        TickUse();
    }

    protected override void OnFixedUpdate()
    {
        if (IsProxy)
            return;

        MoveTick();
    }

    [ConCmd("noclip")]
    private static void ToggleNoclip()
    {
        // @TODO: restrict to admins once the new permission API is wired up.
        if (Local is { } player)
            player.Noclip = !player.Noclip;
    }
}
