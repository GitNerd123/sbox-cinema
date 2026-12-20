using Sandbox;

namespace Cinema;

public sealed partial class Player
{
    /// <summary>
    /// The usable the player is currently using via their interaction key.
    /// </summary>
    public ICinemaUse Using { get; private set; }
    public Vector3 UsePoint { get; private set; }
    public float InteractRange => 85;
    public bool HideUsePrompt { get; set; } = false;
    public bool IsUsingSomething => Using is Component c && c.IsValid();

    public bool IsUseDisabled() => IsMenuOpen || InGame;

    /// <summary>
    /// Runs on the owning client. Interactables that change shared state should forward
    /// to the host themselves (e.g. with <c>[Rpc.Host]</c>) from <see cref="ICinemaUse.OnUse"/>.
    /// </summary>
    private void TickUse()
    {
        if (Input.Pressed("use"))
        {
            if (IsToggleUse(Using))
            {
                StopUsing();
                return;
            }

            Using = FindUsable();

            if (Using == null && !IsUseDisabled())
            {
                UseFail();
                return;
            }

            if (Using == null)
                return;

            if (Using.OnUse(this))
                return;

            StopUsing();
            return;
        }

        if (!IsUsingSomething)
            return;

        // Moved too far away while using
        if (UsePoint.DistanceSquared(EyePosition) > InteractRange * InteractRange)
        {
            StopUsing();
            return;
        }

        if (IsToggleUse(Using))
            return;

        if (!Input.Down("use"))
        {
            StopUsing();
            return;
        }

        if (Using.OnUse(this))
            return;

        StopUsing();
    }

    /// <summary>
    /// Find a usable for this player to use.
    /// </summary>
    public ICinemaUse FindUsable(bool includeUnable = false)
    {
        if (IsUseDisabled())
            return null;

        var end = EyePosition + EyeRotation.Forward * InteractRange;

        // First try a direct 0 width line
        var tr = Scene.Trace.Ray(EyePosition, end)
            .IgnoreGameObjectHierarchy(GameObject)
            .Run();

        var usable = GetValidUsable(tr.GameObject, includeUnable);

        // Nothing found, try a wider search
        if (usable == null)
        {
            tr = Scene.Trace.Ray(EyePosition, end)
                .Radius(15)
                .IgnoreGameObjectHierarchy(GameObject)
                .Run();

            usable = GetValidUsable(tr.GameObject, includeUnable);
            if (usable == null)
                return null;
        }

        UsePoint = tr.HitPosition;
        return usable;
    }

    /// <summary>
    /// Walks up from the hit object looking for a usable component, like the old parent-entity search.
    /// </summary>
    private ICinemaUse GetValidUsable(GameObject obj, bool includeUnable)
    {
        while (obj.IsValid())
        {
            foreach (var use in obj.Components.GetAll<ICinemaUse>())
            {
                if (IsValidUse(use, includeUnable))
                    return use;
            }

            obj = obj.Parent;
        }

        return null;
    }

    private bool IsValidUse(ICinemaUse use, bool includeUnable)
    {
        if (use is Component { Enabled: false })
            return false;

        if (use.IsUsable(this))
            return true;

        return includeUnable && use.ShowCannotUsePrompt;
    }

    private static bool IsToggleUse(ICinemaUse use) => use is not null && use.ToggleUse;

    /// <summary>
    /// Player tried to use something but there was nothing there.
    /// Tradition is to give a disappointed boop.
    /// </summary>
    private void UseFail()
    {
        Sound.Play("player_use_fail", WorldPosition);
    }

    /// <summary>
    /// Tells the player to stop using the current usable. Returns true if it was stopped.
    /// </summary>
    public bool StopUsing(ICinemaUse usable = null)
    {
        usable ??= Using;

        if (!IsUsingSomething)
        {
            Log.Warning($"Not using anything: {usable}");
            return false;
        }

        if (usable != Using)
        {
            Log.Warning($"Using another: {Using} but told to stop using {usable}");
            return false;
        }

        var canStopUsing = Using.OnStopUse(this);
        if (canStopUsing)
            Using = null;

        return canStopUsing;
    }
}
