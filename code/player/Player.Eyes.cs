using Sandbox;

namespace Cinema;

public sealed partial class Player
{
    // Eye state is derived from the synced EyeAngles and the transform now, rather than networked directly.
    public Vector3 EyeLocalPosition => Vector3.Up * _eyeHeight;
    public Rotation EyeLocalRotation => WorldRotation.Inverse * EyeAngles.ToRotation();

    public Vector3 EyePosition => WorldPosition + EyeLocalPosition;
    public Rotation EyeRotation => EyeAngles.ToRotation();

    public Ray AimRay => new(EyePosition, EyeRotation.Forward);
}
