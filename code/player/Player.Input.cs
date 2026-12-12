using Sandbox;

namespace Cinema;

public sealed partial class Player
{
    /// <summary>Should be Input.AnalogMove.</summary>
    public Vector3 MoveInput { get; private set; }

    /// <summary>View angles, accumulated from Input.AnalogLook. Replicated so others see where we look.</summary>
    [Sync]
    public Angles EyeAngles { get; set; }

    private void UpdateInput()
    {
        MoveInput = Input.AnalogMove;

        if (IsMenuOpen)
            return;

        var angles = EyeAngles + Input.AnalogLook;
        // Since we're a FPS game, clamp pitch between -90 and 90.
        EyeAngles = angles.WithPitch(angles.pitch.Clamp(-90f, 90f));

        if (Input.Pressed("view"))
            ThirdPersonCamera = !ThirdPersonCamera;

        if (Input.Pressed("swap_shoulder"))
            ThirdPersonSwapShoulder();
    }
}
