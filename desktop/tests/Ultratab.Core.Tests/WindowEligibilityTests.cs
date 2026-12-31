using Ultratab.Core;
using Xunit;

namespace Ultratab.Core.Tests;

public class WindowEligibilityTests
{
    [Fact]
    public void ChromeLikeWindowCanJoin()
    {
        var chrome = Snapshot(title: "Inbox - Google Chrome", process: "chrome", className: "Chrome_WidgetWin_1");

        Assert.True(WindowEligibility.CanJoinGroup(chrome, out var reason));
        Assert.Equal("", reason);
    }

    [Fact]
    public void NotepadCanJoin()
    {
        var notepad = Snapshot(title: "Untitled - Notepad", process: "notepad", className: "Notepad");

        Assert.True(WindowEligibility.CanJoinGroup(notepad, out _));
    }

    [Fact]
    public void OwnedDialogStaysOut()
    {
        var dialog = Snapshot(title: "Save As", hasOwner: true);

        Assert.False(WindowEligibility.CanJoinGroup(dialog, out var reason));
        Assert.Contains("dialog", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToolWindowStaysOut()
    {
        var tool = Snapshot(title: "Find", toolWindow: true);

        Assert.False(WindowEligibility.CanJoinGroup(tool, out _));
    }

    [Fact]
    public void CloakedWindowStaysOut()
    {
        var cloaked = Snapshot(title: "Settings", cloaked: true);

        Assert.False(WindowEligibility.CanJoinGroup(cloaked, out _));
    }

    [Fact]
    public void UntitledWindowStaysOut()
    {
        var untitled = Snapshot(title: "  ");

        Assert.False(WindowEligibility.CanJoinGroup(untitled, out _));
    }

    [Fact]
    public void TinyWindowStaysOut()
    {
        var tiny = Snapshot(title: "Palette", width: 120, height: 80);

        Assert.False(WindowEligibility.CanJoinGroup(tiny, out _));
    }

    [Fact]
    public void MinimizedWindowCanStillJoin()
    {
        var minimized = Snapshot(title: "Notes - Notepad", minimized: true, visible: true, width: 160, height: 28);

        Assert.True(WindowEligibility.CanJoinGroup(minimized, out _));
    }

    [Fact]
    public void UltratabDoesNotGroupItself()
    {
        var self = Snapshot(title: "Ultratab", isSelf: true);

        Assert.False(WindowEligibility.CanJoinGroup(self, out _));
    }

    [Fact]
    public void TaskbarStaysOut()
    {
        var taskbar = Snapshot(title: "Taskbar", className: "Shell_TrayWnd");

        Assert.False(WindowEligibility.CanJoinGroup(taskbar, out _));
    }

    private static WindowSnapshot Snapshot(
        string title = "Window",
        string process = "app",
        string className = "AppWindow",
        bool visible = true,
        bool minimized = false,
        bool cloaked = false,
        bool toolWindow = false,
        bool hasOwner = false,
        bool isSelf = false,
        int width = 800,
        int height = 600)
    {
        return new WindowSnapshot
        {
            Handle = 42,
            Title = title,
            ProcessName = process,
            ClassName = className,
            Visible = visible,
            Minimized = minimized,
            Cloaked = cloaked,
            ToolWindow = toolWindow,
            HasOwner = hasOwner,
            IsSelf = isSelf,
            Width = width,
            Height = height,
        };
    }
}
