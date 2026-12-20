using Sandbox;
using Cinema.UI;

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
        MoveInput = IsMenuOpen ? Vector3.Zero : Input.AnalogMove;

        if (!IsMenuOpen && Input.Pressed("Chat"))
            OpenMenu(ChatBox.Instance);
        else if (!IsMenuOpen && !IsBuilding && Input.Pressed("reload"))
            OpenMenu(MovieQueue.Instance);
        else if (IsMenuOpen && Input.EscapePressed)
        {
            Input.EscapePressed = false;
            CloseMenu();
        }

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
