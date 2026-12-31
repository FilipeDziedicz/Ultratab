using Ultratab.Core;
using Xunit;

namespace Ultratab.Core.Tests;

public class GroupLayoutTests
{
    private static readonly ScreenRect WorkArea = new(0, 0, 1920, 1040);

    [Fact]
    public void TabBarSitsAboveTheWindow()
    {
        var window = new ScreenRect(100, 120, 900, 640);

        var tabBar = GroupLayout.TabBarAbove(window, 78, WorkArea);

        Assert.Equal(100, tabBar.X);
        Assert.Equal(42, tabBar.Y);
        Assert.Equal(900, tabBar.Width);
        Assert.Equal(78, tabBar.Height);
    }

    [Fact]
    public void WindowAtTheTopMovesDownToMakeRoomForTheBar()
    {
        var window = new ScreenRect(80, 10, 800, 600);

        var (tabBar, fitted) = GroupLayout.Fit(window, 78, WorkArea);

        Assert.Equal(0, tabBar.Y);
        Assert.Equal(78, fitted.Y);
        Assert.Equal(80, fitted.X);
    }

    [Fact]
    public void DraggingTheTabBarMovesTheWindowByTheSameOffset()
    {
        var window = new ScreenRect(100, 120, 900, 640);
        var previousBar = new ScreenRect(100, 42, 900, 78);
        var nextBar = new ScreenRect(140, 72, 900, 78);

        var moved = GroupLayout.MoveWindowWithTabBar(window, previousBar, nextBar);

        Assert.Equal(140, moved.X);
        Assert.Equal(150, moved.Y);
        Assert.Equal(900, moved.Width);
        Assert.Equal(640, moved.Height);
    }
}
