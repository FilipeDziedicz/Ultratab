using Ultratab.Core;
using Xunit;

namespace Ultratab.Core.Tests;

public class WindowGroupTests
{
    [Fact]
    public void AddSelectsTheNewWindow()
    {
        var group = new WindowGroup();
        var chrome = new GroupMember(1, "Chrome", "chrome");

        Assert.Equal(GroupChange.Added, group.Add(chrome));
        Assert.Same(chrome, group.Active);
        Assert.Single(group.Members);
    }

    [Fact]
    public void SwitchingTabsDoesNotRemoveWindows()
    {
        var group = GroupWithChromeAndNotepad();

        Assert.Equal(GroupChange.Selected, group.Select(1));
        Assert.Equal(1, group.Active?.Handle);
        Assert.Equal(2, group.Members.Count);
    }

    [Fact]
    public void RemovingATabLeavesTheOtherWindowInTheGroup()
    {
        var group = GroupWithChromeAndNotepad();
        group.Select(2);

        Assert.Equal(GroupChange.Removed, group.Remove(2));
        Assert.Single(group.Members);
        Assert.Equal(1, group.Active?.Handle);
    }

    [Fact]
    public void RemovingTheLastTabEmptiesTheGroup()
    {
        var group = new WindowGroup();
        group.Add(new GroupMember(1, "Chrome", "chrome"));

        Assert.Equal(GroupChange.Removed, group.Remove(1));
        Assert.True(group.IsEmpty);
        Assert.Null(group.Active);
    }

    [Fact]
    public void AddingTheSameWindowAgainOnlySelectsIt()
    {
        var group = GroupWithChromeAndNotepad();

        Assert.Equal(GroupChange.AlreadyPresent, group.Add(new GroupMember(1, "Chrome updated", "chrome")));
        Assert.Equal(2, group.Members.Count);
        Assert.Equal(1, group.Active?.Handle);
        Assert.Equal("Chrome updated", group.Find(1)?.Title);
    }

    [Fact]
    public void LongTitlesAreShortenedForTheTab()
    {
        var member = new GroupMember(1, new string('A', 50), "chrome");

        Assert.EndsWith("...", member.TabLabel);
        Assert.Equal(42, member.TabLabel.Length);
    }

    private static WindowGroup GroupWithChromeAndNotepad()
    {
        var group = new WindowGroup();
        group.Add(new GroupMember(1, "Chrome", "chrome"));
        group.Add(new GroupMember(2, "Notepad", "notepad"));
        return group;
    }
}
