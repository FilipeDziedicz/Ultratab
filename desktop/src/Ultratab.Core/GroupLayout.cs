namespace Ultratab.Core;

/// <summary>
/// Places the Ultratab bar above the selected app window.
/// The app window stays a normal top-level window. It is not reparented.
/// </summary>
public static class GroupLayout
{
    public static (ScreenRect TabBar, ScreenRect Window) Fit(
        ScreenRect window,
        int tabBarHeight,
        ScreenRect workArea)
    {
        var fittedWindow = window;
        var tabY = window.Y - tabBarHeight;

        if (tabY < workArea.Y)
        {
            tabY = workArea.Y;
            fittedWindow = fittedWindow.WithPosition(window.X, workArea.Y + tabBarHeight);
        }

        if (fittedWindow.X < workArea.X)
        {
            fittedWindow = fittedWindow.WithPosition(workArea.X, fittedWindow.Y);
        }

        var tabBar = new ScreenRect(fittedWindow.X, tabY, Math.Max(fittedWindow.Width, 320), tabBarHeight);
        return (tabBar, fittedWindow);
    }

    public static ScreenRect TabBarAbove(ScreenRect window, int tabBarHeight, ScreenRect workArea)
    {
        var y = window.Y - tabBarHeight;
        if (y < workArea.Y)
        {
            y = workArea.Y;
        }

        return new ScreenRect(window.X, y, Math.Max(window.Width, 320), tabBarHeight);
    }

    public static ScreenRect MoveWindowWithTabBar(ScreenRect window, ScreenRect previousTabBar, ScreenRect nextTabBar)
    {
        var dx = nextTabBar.X - previousTabBar.X;
        var dy = nextTabBar.Y - previousTabBar.Y;
        return window.WithPosition(window.X + dx, window.Y + dy);
    }
}
