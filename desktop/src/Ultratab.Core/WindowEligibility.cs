namespace Ultratab.Core;

/// <summary>
/// Decides whether a running window can become an Ultratab tab.
/// Dialogs, owned windows, tool windows, and tiny windows stay outside the group.
/// Chrome is accepted as one whole window. Its own tabs are not inspected.
/// </summary>
public static class WindowEligibility
{
    public const int MinWidth = 200;
    public const int MinHeight = 120;

    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "NotifyIconOverflowWindow",
        "Windows.UI.Core.CoreWindow",
        "ForegroundStaging",
        "ApplicationManager_DesktopShellWindow",
        "EdgeUiInputTopWndClass",
        "NativeHWNDHost",
        "DummyDWMListenerWindow",
    };

    public static bool CanJoinGroup(WindowSnapshot window, out string reason)
    {
        if (window.IsSelf)
        {
            reason = "Ultratab does not group its own tab bar.";
            return false;
        }

        if (IgnoredClasses.Contains(window.ClassName))
        {
            reason = "This is a shell window, not an app window.";
            return false;
        }

        if (window.Cloaked)
        {
            reason = "This window is cloaked and is not shown on the desktop.";
            return false;
        }

        if (window.ToolWindow || window.NoActivate)
        {
            reason = "Tool windows and overlays stay outside the group.";
            return false;
        }

        if (window.HasOwner)
        {
            reason = "Owned windows and dialogs stay outside the group.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(window.Title))
        {
            reason = "Windows without a title stay outside the group.";
            return false;
        }

        if (!window.Visible && !window.Minimized)
        {
            reason = "Hidden windows are not listed.";
            return false;
        }

        if (!window.Minimized && (window.Width < MinWidth || window.Height < MinHeight))
        {
            reason = "This window is too small to be a useful tab.";
            return false;
        }

        reason = "";
        return true;
    }
}
