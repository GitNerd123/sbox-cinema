using Sandbox;

namespace Cinema;

public interface IEyes
{
    public Vector3 EyeLocalPosition { get; }
    public Rotation EyeLocalRotation { get; }

    public Vector3 EyePosition { get; }

    public Rotation EyeRotation { get; }

    public Ray AimRay { get; }
}
