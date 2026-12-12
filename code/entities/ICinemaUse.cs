using Sandbox;

namespace Cinema;

/// <summary>
/// Implemented by a <see cref="Component"/> on any object the player can interact with.
/// Replaces the old <c>IUse</c>/<c>ICinemaUse</c> entity interfaces.
/// </summary>
public interface ICinemaUse
{
    /// <summary>
    /// Can this player use this right now?
    /// </summary>
    public bool IsUsable(Player user) => true;

    /// <summary>
    /// Called while the player is using this. Return true to keep being used (held/toggled).
    /// </summary>
    public bool OnUse(Player user);

    /// <summary>
    /// Text to show after "Press/Hold {Interact Key} to ...."
    /// In the UI interaction prompt
    /// Only used client-side for UI purposes
    /// </summary>
    public string UseText => "Use";

    /// <summary>
    /// Text to show when this cannot be used.
    /// `ShowCannotUsePrompt` must be true for this to show.
    /// Only used client-side for UI purposes
    /// </summary>
    public string CannotUseText => "Cannot use now";

    /// <summary>
    /// Called when a player stops using this.
    /// Returns true if the player can stop using this.
    /// Returns false if the player should not be allowed to stop using it.
    /// </summary>
    public bool OnStopUse(Player user) => true;

    /// <summary>
    /// Should we show a "Cannot use" prompt
    /// Only used client-side for UI purposes
    /// </summary>
    public bool ShowCannotUsePrompt => false;

    /// <summary>
    /// Does this require you to hold the interact key to complete a timed action
    /// A user can be prevented from "stopping use" by returning false in OnStopUse
    /// </summary>
    public bool TimedUse => false;

    /// <summary>
    /// Percentage [0, 1] complete of this timed action
    /// Only used client-side for UI purposes
    /// </summary>
    public float TimedUsePercentage => 0;

    /// <summary>
    /// Is the use of this toggled on/off instead of held
    /// A user can be prevented from "stopping use" by returning false in OnStopUse
    /// </summary>
    public bool ToggleUse => false;
}
