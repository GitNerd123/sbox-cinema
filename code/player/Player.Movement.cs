using Sandbox;
using Sandbox.Citizen;

namespace Cinema;

public sealed partial class Player
{
    // Speeds taken from the old Walk/Sprint/Sneak/Crouch mechanics.
    public const float WalkSpeed = 200f;
    public const float SprintSpeed = 320f;
    public const float SneakSpeed = 100f;
    public const float CrouchSpeed = 120f;
    public const float JumpPower = 300f;
    public const float StandingEyeHeight = 64f;
    public const float CrouchingEyeHeight = 40f;

    [Sync]
    public bool IsCrouching { get; set; }

    public bool Noclip { get; set; }

    private float _eyeHeight = StandingEyeHeight;

    private float GetWishSpeed()
    {
        if (IsCrouching) return CrouchSpeed;
        if (Input.Down("Walk")) return SneakSpeed;
        if (Input.Down("Run")) return SprintSpeed;
        return WalkSpeed;
    }

    private void MoveTick()
    {
        if (!Controller.IsValid())
            return;

        if (InGame)
        {
            Controller.Velocity = Ball.Body.IsValid() ? Ball.Body.Velocity : Vector3.Zero;
            WorldPosition = Ball.RiderPosition;
            if (Controller.Velocity.WithZ(0).Length > 20f)
                WorldRotation = Rotation.LookAt(Controller.Velocity.WithZ(0));
            return;
        }

        if (IsSeated)
        {
            Controller.Velocity = Vector3.Zero;
            WorldPosition = Seat.SeatPosition;
            WorldRotation = Seat.WorldRotation;
            if (Input.Pressed("Jump"))
                StopUsing();
            return;
        }

        IsCrouching = Input.Down("Duck") && !Noclip;
        Controller.Height = IsCrouching ? 48f : 72f;

        var yaw = Rotation.FromYaw(EyeAngles.yaw);

        if (Noclip)
        {
            var look = EyeAngles.ToRotation();
            var dir = MoveInput.x * look.Forward + MoveInput.y * look.Right;
            WorldPosition += dir * SprintSpeed * 2f * Time.Delta;
            Controller.Velocity = Vector3.Zero;
            WorldRotation = yaw;
            return;
        }

        var wish = (yaw * new Vector3(MoveInput.x, MoveInput.y, 0)).ClampLength(1f) * GetWishSpeed();
        var gravity = Scene.PhysicsWorld.Gravity;

        if (Controller.IsOnGround)
        {
            Controller.Velocity = Controller.Velocity.WithZ(0);
            Controller.Accelerate(wish);
            Controller.ApplyFriction(4.0f);

            if (!IsMenuOpen && Input.Pressed("Jump"))
            {
                Controller.Punch(Vector3.Up * JumpPower);
                Animator?.TriggerJump();
            }
        }
        else
        {
            Controller.Velocity += gravity * Time.Delta * 0.5f;
            Controller.Accelerate(wish.ClampLength(50f));
            Controller.ApplyFriction(0.1f);
        }

        Controller.Move();

        if (!Controller.IsOnGround)
            Controller.Velocity += gravity * Time.Delta * 0.5f;
        else
            Controller.Velocity = Controller.Velocity.WithZ(0);

        WorldRotation = Rotation.Lerp(WorldRotation, yaw, Time.Delta * 10f);
    }

    private void UpdateAnimation()
    {
        if (!Animator.IsValid() || !Controller.IsValid())
            return;

        Animator.IsSitting = IsSeated;
        Animator.Sitting = IsSeated ? CitizenAnimationHelper.SittingStyle.Chair1 : CitizenAnimationHelper.SittingStyle.None;
        Animator.WithVelocity(Controller.Velocity);
        Animator.IsGrounded = InGame || Controller.IsOnGround;
        Animator.WithLook(EyeAngles.Forward, 1f, 0.75f, 0.5f);
        Animator.DuckLevel = IsCrouching ? 1f : 0f;
        Animator.MoveStyle = Input.Down("Run")
            ? CitizenAnimationHelper.MoveStyles.Run
            : CitizenAnimationHelper.MoveStyles.Walk;
    }

    private void UpdateEyes()
    {
        _eyeHeight = _eyeHeight.LerpTo(IsCrouching ? CrouchingEyeHeight : StandingEyeHeight, Time.Delta * 10f);
    }
}
