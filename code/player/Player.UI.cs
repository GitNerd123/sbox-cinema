using Sandbox;
using Cinema.UI;

namespace Cinema;

public sealed partial class Player
{
    /// <summary>
    /// True if this player has a menu open. Synced so the host and other clients can see it.
    /// </summary>
    public bool IsMenuOpen => !string.IsNullOrEmpty(ActiveMenuName);

    /// <summary>
    /// Name of the currently open menu, or <c>string.Empty</c> if no menu is open.
    /// </summary>
    [Sync]
    public string ActiveMenuName { get; private set; } = "";

    /// <summary>
    /// Only valid on the owning client.
    /// </summary>
    public IMenuScreen ActiveMenu
    {
        get => _activeMenu;
        private set
        {
            _activeMenu = value;
            // Keep this an empty string rather than null so it networks cleanly.
            ActiveMenuName = value?.Name ?? "";
        }
    }
    private IMenuScreen _activeMenu;

    /// <summary>Opens the specified menu, closing any other open menu.</summary>
    public void OpenMenu(IMenuScreen menu)
    {
        if (menu == null)
            return;

        if (ActiveMenu != null)
            CloseMenu();

        ActiveMenu = menu.Open() ? menu : null;
        Mouse.Visibility = ActiveMenu != null ? MouseVisibility.Visible : MouseVisibility.Auto;
    }

    /// <summary>
    /// Closes the open menu, or if <c>specificMenu</c> is set, only closes that menu.
    /// </summary>
    public void CloseMenu(IMenuScreen specificMenu = null)
    {
        if (specificMenu != null && specificMenu != ActiveMenu)
            return;

        ActiveMenu?.Close();
        ActiveMenu = null;
        Mouse.Visibility = MouseVisibility.Auto;
    }

    public void ToggleMenu(IMenuScreen menu)
    {
        if (ActiveMenu == menu)
            CloseMenu(menu);
        else
            OpenMenu(menu);
    }

    // @TODO(port): hook up MovieQueue (reload), JobMenu (jobmenu), Scoreboard (Score) and Chat (Chat)
    // via ToggleMenu once those modules are ported out of _pending/.
}
