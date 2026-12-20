using Sandbox;

namespace Cinema;

public sealed partial class Player
{
    // default
    public bool isRightShoulderView;

    private float _fov = -1f;

    public void ThirdPersonSwapShoulder()
    {
        if (!ThirdPersonCamera)
            return;

        isRightShoulderView = !isRightShoulderView;
    }

    private void UpdateCamera()
    {
        if (!Camera.IsValid())
            return;

        var defaultFov = Preferences.FieldOfView;
        if (_fov < 0) _fov = defaultFov;
        _fov = Input.Down("Zoom") ? MathX.Lerp(_fov, 30f, Time.Delta * 7f) : defaultFov;
        Camera.FieldOfView = _fov;

        var rot = EyeRotation * DrunkSway;

        if (InGame)
        {
            Ball.UpdateCamera(Camera, rot);
            SetBodyVisible(true);
            return;
        }

        if (ThirdPersonCamera)
        {
            var center = WorldPosition + Vector3.Up * 80;
            var scale = WorldScale.x;
            var side = (isRightShoulderView ? 1 : -1) * 32 * scale;
            var target = center + rot.Right * side + rot.Forward * -(130f * scale);

            var tr = Scene.Trace.Ray(center, target)
                .WithAnyTags("solid")
                .IgnoreGameObjectHierarchy(GameObject)
                .Radius(8)
                .Run();

            Camera.WorldPosition = tr.EndPosition;
            Camera.WorldRotation = rot;
            Camera.ZNear = 1f;
            SetBodyVisible(true);
        }
        else
        {
            Camera.WorldPosition = EyePosition;
            Camera.WorldRotation = rot;
            Camera.ZNear = 0.5f;
            // Keep the shadow but don't render our own body in first person.
            SetBodyVisible(false);
        }
    }

    private void SetBodyVisible(bool visible)
    {
        if (!Body.IsValid())
            return;

        Body.RenderType = visible
            ? ModelRenderer.ShadowRenderType.On
            : ModelRenderer.ShadowRenderType.ShadowsOnly;
    }
}
