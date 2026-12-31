namespace Ultratab.Core;

public enum GroupChange
{
    None,
    Added,
    Selected,
    Removed,
    AlreadyPresent,
    NotFound,
}

/// <summary>
/// In-memory window group. Removing a member never means closing the app.
/// The Windows layer is responsible for showing, hiding, and focusing windows.
/// </summary>
public sealed class WindowGroup
{
    private readonly List<GroupMember> _members = new();

    public IReadOnlyList<GroupMember> Members => _members;

    public GroupMember? Active { get; private set; }

    public bool IsEmpty => _members.Count == 0;

    public GroupChange Add(GroupMember member)
    {
        var existing = Find(member.Handle);
        if (existing is not null)
        {
            existing.Title = member.Title;
            Active = existing;
            return GroupChange.AlreadyPresent;
        }

        _members.Add(member);
        Active = member;
        return GroupChange.Added;
    }

    public GroupChange Select(long handle)
    {
        var member = Find(handle);
        if (member is null)
        {
            return GroupChange.NotFound;
        }

        if (ReferenceEquals(Active, member))
        {
            return GroupChange.None;
        }

        Active = member;
        return GroupChange.Selected;
    }

    public GroupChange Remove(long handle)
    {
        var index = _members.FindIndex(member => member.Handle == handle);
        if (index < 0)
        {
            return GroupChange.NotFound;
        }

        var removingActive = Active is not null && Active.Handle == handle;
        _members.RemoveAt(index);

        if (_members.Count == 0)
        {
            Active = null;
        }
        else if (removingActive)
        {
            var nextIndex = Math.Min(index, _members.Count - 1);
            Active = _members[nextIndex];
        }

        return GroupChange.Removed;
    }

    public GroupMember? Find(long handle) =>
        _members.FirstOrDefault(member => member.Handle == handle);

    public void UpdateTitle(long handle, string title)
    {
        var member = Find(handle);
        if (member is not null)
        {
            member.Title = title;
        }
    }
}
